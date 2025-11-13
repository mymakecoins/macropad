import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';
import 'package:usb_serial/usb_serial.dart';
import 'package:usb_serial/transaction.dart';
import '../models/connection_status.dart';
import 'transport_service.dart';

class UsbSerialService implements TransportService {
  @override
  String get transportName => 'USB Serial';

  UsbPort? _port;
  final StreamController<ConnectionStatus> _statusController =
      StreamController<ConnectionStatus>.broadcast();
  final StreamController<Map<String, dynamic>> _messageController =
      StreamController<Map<String, dynamic>>.broadcast();

  Stream<ConnectionStatus> get statusStream => _statusController.stream;
  Stream<Map<String, dynamic>> get messageStream => _messageController.stream;

  ConnectionStatus _status = ConnectionStatus.disconnected;
  @override
  ConnectionStatus get status => _status;
  
  @override
  bool get isConnected => status == ConnectionStatus.connected;

  Timer? _reconnectTimer;
  String? _lastPortName;
  int _reconnectAttempts = 0;
  static const int maxReconnectAttempts = 30;
  static const int baudRate = 115200;

  final StringBuffer _messageBuffer = StringBuffer();
  static const String messageDelimiter = '\n';

  @override
  Future<bool> connect(String address, {String? pin}) async {
    try {
      _updateStatus(ConnectionStatus.connecting);
      _lastPortName = address;

      // Listar dispositivos USB disponíveis
      List<UsbDevice> devices = await UsbSerial.listDevices();
      
      if (devices.isEmpty) {
        _updateStatus(ConnectionStatus.error);
        return false;
      }

      // Se address é um nome de porta específico, tentar encontrar
      UsbDevice? targetDevice;
      if (address.isNotEmpty) {
        // Tentar encontrar por nome ou ID
        targetDevice = devices.firstWhere(
          (device) => device.deviceName == address || 
                     device.deviceId.toString() == address,
          orElse: () => devices.first,
        );
      } else {
        // Usar o primeiro dispositivo disponível
        targetDevice = devices.first;
      }

      if (targetDevice == null) {
        _updateStatus(ConnectionStatus.error);
        return false;
      }

      // Criar porta serial
      _port = await UsbSerial.create(
        targetDevice.vid ?? 0,
        targetDevice.pid ?? 0,
      );
      
      if (_port == null) {
        _updateStatus(ConnectionStatus.error);
        return false;
      }

      // Configurar porta
      bool openResult = await _port!.open();
      if (!openResult) {
        _updateStatus(ConnectionStatus.error);
        return false;
      }

      await _port!.setDTR(true);
      await _port!.setRTS(true);
      await _port!.setPortParameters(
        baudRate,
        UsbPort.DATABITS_8,
        UsbPort.STOPBITS_1,
        UsbPort.PARITY_NONE,
      );

      // Escutar dados recebidos
      _port!.inputStream?.listen(
        (Uint8List data) {
          try {
            final text = String.fromCharCodes(data);
            _messageBuffer.write(text);

            // Processar mensagens completas
            final bufferContent = _messageBuffer.toString();
            final messages = bufferContent.split(messageDelimiter);

            // Manter mensagem incompleta no buffer
            _messageBuffer.clear();
            if (bufferContent.endsWith(messageDelimiter)) {
              // Todas as mensagens foram processadas
            } else if (messages.isNotEmpty) {
              // Última mensagem pode estar incompleta
              _messageBuffer.write(messages.last);
            }

            // Processar mensagens completas
            for (int i = 0; i < messages.length - (bufferContent.endsWith(messageDelimiter) ? 0 : 1); i++) {
              final messageText = messages[i].trim();
              if (messageText.isEmpty) continue;

              try {
                final message = jsonDecode(messageText) as Map<String, dynamic>;
                _handleMessage(message);
              } catch (e) {
                // Ignorar mensagens inválidas
              }
            }
          } catch (e) {
            // Erro ao processar dados
          }
        },
        onError: (error) {
          _updateStatus(ConnectionStatus.error);
          _scheduleReconnect();
        },
        onDone: () {
          _updateStatus(ConnectionStatus.disconnected);
          _scheduleReconnect();
        },
        cancelOnError: false,
      );

      // Enviar mensagem de pareamento se necessário
      if (pin != null) {
        sendMessage({
          'type': 'PAIR',
          'pin': pin,
        });
      }

      _updateStatus(ConnectionStatus.connected);
      _reconnectAttempts = 0;
      return true;
    } catch (e) {
      _updateStatus(ConnectionStatus.error);
      _scheduleReconnect();
      return false;
    }
  }

  void _handleMessage(Map<String, dynamic> message) {
    final type = message['type'] as String?;

    switch (type) {
      case 'PAIR_SUCCESS':
        _updateStatus(ConnectionStatus.connected);
        break;
      case 'PAIR_FAILED':
        _updateStatus(ConnectionStatus.error);
        break;
      case 'STATUS':
        // Atualizar status baseado na mensagem
        break;
      default:
        _messageController.add(message);
    }
  }

  @override
  void sendMessage(Map<String, dynamic> message) {
    if (_port != null && _status == ConnectionStatus.connected) {
      try {
        final json = jsonEncode(message);
        final data = Uint8List.fromList(utf8.encode(json + messageDelimiter));
        _port!.write(data);
      } catch (e) {
        // Erro ao enviar mensagem
      }
    }
  }

  @override
  void sendExecuteCommand(String buttonId) {
    sendMessage({
      'type': 'EXECUTE',
      'buttonId': buttonId,
    });
  }

  void _updateStatus(ConnectionStatus newStatus) {
    if (_status != newStatus) {
      _status = newStatus;
      _statusController.add(newStatus);
    }
  }

  void _scheduleReconnect() {
    if (_reconnectAttempts >= maxReconnectAttempts) {
      return; // Parar tentativas após 5 minutos
    }

    _reconnectTimer?.cancel();
    _reconnectTimer = Timer(const Duration(seconds: 10), () {
      _reconnectAttempts++;
      if (_lastPortName != null) {
        connect(_lastPortName!);
      }
    });
  }

  @override
  void disconnect() {
    _reconnectTimer?.cancel();
    _reconnectAttempts = maxReconnectAttempts; // Parar reconexões
    
    _port?.close();
    _port = null;
    
    _updateStatus(ConnectionStatus.disconnected);
  }

  @override
  void dispose() {
    disconnect();
    _statusController.close();
    _messageController.close();
  }

  /// Lista dispositivos USB disponíveis
  static Future<List<UsbDevice>> listDevices() async {
    try {
      return await UsbSerial.listDevices();
    } catch (e) {
      return [];
    }
  }
}


