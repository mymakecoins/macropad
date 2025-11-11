import 'dart:async';
import 'dart:io';
import 'dart:convert';
import '../models/server_info.dart';

class DiscoveryService {
  static const int discoveryPort = 8765;
  static const String discoveryMessage = 'MACRO_PAD_DISCOVERY';
  static const Duration discoveryTimeout = Duration(seconds: 5);

  final StreamController<ServerInfo> _serverController = StreamController<ServerInfo>.broadcast();
  Stream<ServerInfo> get serverStream => _serverController.stream;

  RawDatagramSocket? _socket;
  Timer? _broadcastTimer;
  Timer? _timeoutTimer;

  Future<void> startDiscovery() async {
    try {
      _socket = await RawDatagramSocket.bind(InternetAddress.anyIPv4, 0);
      _socket?.broadcastEnabled = true;

      // Escutar respostas
      _socket?.listen((RawSocketEvent event) {
        if (event == RawSocketEvent.read) {
          final datagram = _socket?.receive();
          if (datagram != null) {
            final message = utf8.decode(datagram.data);
            try {
              final json = jsonDecode(message) as Map<String, dynamic>;
              if (json['type'] == 'DISCOVERY_RESPONSE') {
                final serverInfo = ServerInfo.fromJson(json['server'] as Map<String, dynamic>);
                _serverController.add(serverInfo);
              }
            } catch (e) {
              // Ignorar mensagens inválidas
            }
          }
        }
      });

      // Enviar broadcast periódico
      _broadcastTimer = Timer.periodic(const Duration(seconds: 1), (timer) {
        _sendDiscoveryBroadcast();
      });

      // Enviar primeiro broadcast imediatamente
      _sendDiscoveryBroadcast();

      // Timeout após 5 segundos
      _timeoutTimer = Timer(discoveryTimeout, () {
        stopDiscovery();
      });
    } catch (e) {
      _serverController.addError(e);
    }
  }

  void _sendDiscoveryBroadcast() {
    if (_socket == null) return;

    final message = utf8.encode(discoveryMessage);
    try {
      _socket?.send(
        message,
        InternetAddress('255.255.255.255'),
        discoveryPort,
      );
    } catch (e) {
      // Ignorar erros de envio
    }
  }

  void stopDiscovery() {
    _broadcastTimer?.cancel();
    _timeoutTimer?.cancel();
    _socket?.close();
    _socket = null;
  }

  void dispose() {
    stopDiscovery();
    _serverController.close();
  }
}

