import 'dart:async';
import 'dart:convert';
import 'package:web_socket_channel/web_socket_channel.dart';
import '../../models/v3/v3_models.dart';

class V3WebSocketClient {
  final String serverUrl;
  final String token;
  WebSocketChannel? _channel;
  final StreamController<V3ExecutionEvent> _eventsController = StreamController<V3ExecutionEvent>.broadcast();
  bool _isConnected = false;
  Timer? _pingTimer;

  V3WebSocketClient({
    required this.serverUrl,
    required this.token,
  });

  bool get isConnected => _isConnected;
  Stream<V3ExecutionEvent> get events => _eventsController.stream;

  Future<void> connect() async {
    if (_isConnected) return;

    final wsUri = Uri.parse(serverUrl.replaceFirst('http', 'ws') + '/ws/v1?token=$token');
    _channel = WebSocketChannel.connect(wsUri);
    _isConnected = true;

    _channel!.stream.listen(
      (message) {
        try {
          final json = jsonDecode(message.toString()) as Map<String, dynamic>;
          final type = json['type'] as String?;
          if (type == 'execution_state_changed') {
            _eventsController.add(V3ExecutionEvent.fromJson(json));
          }
        } catch (_) {
          // Ignorar mensagens malformadas
        }
      },
      onError: (error) {
        _handleDisconnect();
      },
      onDone: () {
        _handleDisconnect();
      },
    );

    // Heartbeat ping a cada 15 segundos
    _pingTimer?.cancel();
    _pingTimer = Timer.periodic(const Duration(seconds: 15), (_) => sendPing());
  }

  void executeMacro(String macroId, String requestId) {
    if (!_isConnected || _channel == null) return;

    final payload = jsonEncode({
      'type': 'execute_macro',
      'requestId': requestId,
      'macroId': macroId,
    });

    _channel!.sink.add(payload);
  }

  void sendPing() {
    if (!_isConnected || _channel == null) return;
    _channel!.sink.add(jsonEncode({'type': 'ping'}));
  }

  void _handleDisconnect() {
    _isConnected = false;
    _pingTimer?.cancel();
  }

  Future<void> disconnect() async {
    _handleDisconnect();
    await _channel?.sink.close();
    _channel = null;
  }

  void dispose() {
    disconnect();
    _eventsController.close();
  }
}
