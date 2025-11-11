import 'package:flutter/foundation.dart';
import '../models/connection_status.dart';
import '../models/server_info.dart';
import '../services/discovery_service.dart';
import '../services/websocket_service.dart';

class ConnectionProvider extends ChangeNotifier {
  final DiscoveryService _discoveryService = DiscoveryService();
  final WebSocketService _webSocketService = WebSocketService();

  ConnectionStatus _status = ConnectionStatus.disconnected;
  ServerInfo? _connectedServer;
  List<ServerInfo> _discoveredServers = [];

  ConnectionStatus get status => _status;
  ServerInfo? get connectedServer => _connectedServer;
  List<ServerInfo> get discoveredServers => _discoveredServers;
  bool get isConnected => _status == ConnectionStatus.connected;

  ConnectionProvider() {
    _webSocketService.statusStream.listen((ConnectionStatus status) {
      _status = status;
      notifyListeners();
    });
  }

  Future<void> startDiscovery() async {
    _status = ConnectionStatus.discovering;
    notifyListeners();

    _discoveryService.serverStream.listen((server) {
      if (!_discoveredServers.any((s) => s.id == server.id)) {
        _discoveredServers.add(server);
        notifyListeners();
      }
    });

    await _discoveryService.startDiscovery();
  }

  void stopDiscovery() {
    _discoveryService.stopDiscovery();
    if (_status == ConnectionStatus.discovering) {
      _status = ConnectionStatus.disconnected;
      notifyListeners();
    }
  }

  Future<bool> connectToServer(ServerInfo server, {String? pin}) async {
    _status = ConnectionStatus.connecting;
    notifyListeners();

    final success = await _webSocketService.connect(server.address, pin: pin);
    
    if (success) {
      _connectedServer = server;
    }
    
    notifyListeners();
    return success;
  }

  Future<bool> connectManually(String ipAddress, int port, {String? pin}) async {
    final server = ServerInfo(
      id: 'manual_${DateTime.now().millisecondsSinceEpoch}',
      name: 'Servidor Manual',
      ipAddress: ipAddress,
      port: port,
      discoveredAt: DateTime.now(),
    );

    return await connectToServer(server, pin: pin);
  }

  void sendExecuteCommand(String buttonId) {
    _webSocketService.sendExecuteCommand(buttonId);
  }

  void disconnect() {
    _webSocketService.disconnect();
    _connectedServer = null;
    _status = ConnectionStatus.disconnected;
    notifyListeners();
  }

  @override
  void dispose() {
    _discoveryService.dispose();
    _webSocketService.dispose();
    super.dispose();
  }
}

