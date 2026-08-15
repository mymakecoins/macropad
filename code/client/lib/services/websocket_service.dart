import 'dart:async';
import 'dart:convert';
import 'package:web_socket_channel/web_socket_channel.dart';
import '../models/connection_status.dart';
import 'transport_service.dart';

class WebSocketService implements TransportService {
  @override
  String get transportName => 'WebSocket';
  WebSocketChannel? _channel;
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
  String? _lastServerAddress;
  int _reconnectAttempts = 0;
  static const int maxReconnectAttempts = 30; // 5 minutos (30 * 10s)

  Future<bool> connect(String serverAddress, {String? pin}) async {
    try {
      _updateStatus(ConnectionStatus.connecting);
      _lastServerAddress = serverAddress;

      final uri = Uri.parse('ws://$serverAddress');
      _channel = WebSocketChannel.connect(uri);

      // Escutar mensagens
      _channel!.stream.listen(
        (data) {
          try {
            final message = jsonDecode(data as String) as Map<String, dynamic>;
            _handleMessage(message);
          } catch (e) {
            // Ignorar mensagens inválidas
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

  void sendMessage(Map<String, dynamic> message) {
    if (_channel != null && _status == ConnectionStatus.connected) {
      try {
        _channel!.sink.add(jsonEncode(message));
      } catch (e) {
        // Erro ao enviar mensagem
      }
    }
  }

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
      if (_lastServerAddress != null) {
        connect(_lastServerAddress!);
      }
    });
  }

  void disconnect() {
    _reconnectTimer?.cancel();
    _reconnectAttempts = maxReconnectAttempts; // Parar reconexões
    _channel?.sink.close();
    _channel = null;
    _updateStatus(ConnectionStatus.disconnected);
  }

  void dispose() {
    disconnect();
    _statusController.close();
    _messageController.close();
  }
}

