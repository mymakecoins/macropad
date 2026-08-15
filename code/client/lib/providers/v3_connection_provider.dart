import 'dart:async';
import 'package:flutter/foundation.dart';
import '../models/v3/v3_models.dart';
import '../services/v3/v3_api_client.dart';
import '../services/v3/v3_websocket_client.dart';

enum V3ConnectionStatus {
  disconnected,
  connecting,
  connected,
  revoked,
  offline,
}

class V3ConnectionProvider extends ChangeNotifier {
  V3ApiClient? _apiClient;
  V3WebSocketClient? _wsClient;
  V3ConnectionStatus _status = V3ConnectionStatus.disconnected;
  V3Configuration? _activeConfiguration;
  String? _serverUrl;
  String? _bearerToken;
  String? _deviceId;
  String? _notificationMessage;
  final Map<String, String> _activeExecutions = {};
  StreamSubscription<V3ExecutionEvent>? _wsSubscription;
  Timer? _autoReconnectTimer;

  V3ConnectionStatus get status => _status;
  bool get isConnected => _status == V3ConnectionStatus.connected;
  bool get isRevoked => _status == V3ConnectionStatus.revoked;
  bool get isOffline => _status == V3ConnectionStatus.offline;
  V3Configuration? get activeConfiguration => _activeConfiguration;
  String? get serverUrl => _serverUrl;
  String? get bearerToken => _bearerToken;
  String? get notificationMessage => _notificationMessage;
  Map<String, String> get activeExecutions => Map.unmodifiable(_activeExecutions);
  bool get isExecuting => _activeExecutions.isNotEmpty;

  void clearNotificationMessage() {
    _notificationMessage = null;
    notifyListeners();
  }

  Future<bool> claimAndConnect({
    required String serverUrl,
    required String sessionId,
    required String pin,
    required String rawSecret,
    String deviceName = 'Flutter Mobile',
  }) async {
    _status = V3ConnectionStatus.connecting;
    notifyListeners();

    try {
      _serverUrl = serverUrl;
      final tempApi = V3ApiClient(baseUrl: serverUrl);
      final claimResult = await tempApi.claimDevice(
        sessionId: sessionId,
        pin: pin,
        rawSecret: rawSecret,
        deviceName: deviceName,
        installationId: 'flutter-client-${DateTime.now().millisecondsSinceEpoch}',
      );

      _bearerToken = claimResult.token;
      _deviceId = claimResult.deviceId;
      _apiClient = V3ApiClient(baseUrl: serverUrl, bearerToken: _bearerToken);

      await loadConfigurations();
      await connectWebSocket();

      _status = V3ConnectionStatus.connected;
      _stopAutoReconnectTimer();
      notifyListeners();
      return true;
    } catch (e) {
      _status = V3ConnectionStatus.disconnected;
      notifyListeners();
      return false;
    }
  }

  Future<void> loadConfigurations() async {
    if (_apiClient == null) return;

    try {
      final list = await _apiClient!.listConfigurations();
      if (list.isNotEmpty) {
        _activeConfiguration = list.first;
      }
      if (_status == V3ConnectionStatus.offline) {
        _status = V3ConnectionStatus.connected;
        _stopAutoReconnectTimer();
      }
    } catch (e) {
      if (e.toString().contains('UNAUTHORIZED_REVOKED')) {
        _handleRevoked();
      } else {
        _handleOffline();
      }
    }
    notifyListeners();
  }

  Future<void> connectWebSocket() async {
    if (_serverUrl == null || _bearerToken == null) return;

    await _wsClient?.disconnect();
    _wsClient = V3WebSocketClient(serverUrl: _serverUrl!, token: _bearerToken!);

    _wsSubscription?.cancel();
    _wsSubscription = _wsClient!.events.listen(
      (event) {
        handleExecutionEvent(event);
      },
      onError: (_) {
        _handleOffline();
      },
    );

    await _wsClient!.connect();
  }

  bool executeMacro(String macroId) {
    if (isOffline || _status != V3ConnectionStatus.connected) {
      _notificationMessage = 'Modo Offline (Somente Leitura): Não é possível executar macros sem conexão com o servidor';
      notifyListeners();
      return false;
    }

    if (isExecuting) {
      _notificationMessage = 'Execução em andamento... Aguarde a conclusão da macro atual';
      notifyListeners();
      return false;
    }

    final requestId = 'req-${DateTime.now().microsecondsSinceEpoch}';
    _activeExecutions[requestId] = macroId;
    _notificationMessage = null;

    if (_wsClient != null && _wsClient!.isConnected) {
      _wsClient!.executeMacro(macroId, requestId);
    }

    notifyListeners();
    return true;
  }

  void handleExecutionEvent(V3ExecutionEvent event) {
    final reqId = event.requestId;
    if (event.state == 'Completed') {
      _activeExecutions.remove(reqId);
      _notificationMessage = 'Macro executada com sucesso';
    } else if (event.state == 'Failed' || event.state == 'Rejected') {
      _activeExecutions.remove(reqId);
      _notificationMessage = 'Falha ao executar a macro: ${event.state}';
    } else if (event.state == 'Accepted' || event.state == 'Started') {
      if (reqId.isNotEmpty) {
        _activeExecutions[reqId] = event.type;
      }
    }
    notifyListeners();
  }

  void _handleOffline() {
    _status = V3ConnectionStatus.offline;
    _wsClient?.disconnect();
    _wsClient = null;
    _startAutoReconnectTimer();
    notifyListeners();
  }

  void _startAutoReconnectTimer() {
    if (_autoReconnectTimer != null && _autoReconnectTimer!.isActive) return;
    _autoReconnectTimer = Timer.periodic(const Duration(seconds: 5), (_) async {
      if (_status == V3ConnectionStatus.offline && _serverUrl != null && _bearerToken != null) {
        await loadConfigurations();
        if (_apiClient != null) {
          await connectWebSocket();
        }
      }
    });
  }

  void _stopAutoReconnectTimer() {
    _autoReconnectTimer?.cancel();
    _autoReconnectTimer = null;
  }

  void simulateOfflineWithConfig(V3Configuration config) {
    _activeConfiguration = config;
    _status = V3ConnectionStatus.offline;
    notifyListeners();
  }

  void simulateConnectedState() {
    _status = V3ConnectionStatus.connected;
    notifyListeners();
  }

  void _handleRevoked() {
    _status = V3ConnectionStatus.revoked;
    _bearerToken = null;
    _apiClient = null;
    _wsClient?.disconnect();
    _wsClient = null;
    _stopAutoReconnectTimer();
    _activeExecutions.clear();
    notifyListeners();
  }

  void disconnect() {
    _wsSubscription?.cancel();
    _wsClient?.disconnect();
    _wsClient = null;
    _stopAutoReconnectTimer();
    _activeExecutions.clear();
    _status = V3ConnectionStatus.disconnected;
    notifyListeners();
  }

  @override
  void dispose() {
    disconnect();
    super.dispose();
  }
}
