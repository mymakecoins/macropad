import 'package:flutter/foundation.dart';
import '../models/connection_status.dart';
import '../models/connection_mode.dart';
import '../models/server_info.dart';
import '../services/discovery_service.dart';
import '../services/transport_service.dart';
import '../services/websocket_service.dart';
import '../services/usb_serial_service.dart';

class ConnectionProvider extends ChangeNotifier {
  final DiscoveryService _discoveryService = DiscoveryService();
  final WebSocketService _webSocketService = WebSocketService();
  final UsbSerialService _usbSerialService = UsbSerialService();

  ConnectionMode _connectionMode = ConnectionMode.network;
  TransportService? _currentTransport;
  ConnectionStatus _status = ConnectionStatus.disconnected;
  ServerInfo? _connectedServer;
  List<ServerInfo> _discoveredServers = [];

  ConnectionMode get connectionMode => _connectionMode;
  ConnectionStatus get status => _status;
  ServerInfo? get connectedServer => _connectedServer;
  List<ServerInfo> get discoveredServers => _discoveredServers;
  bool get isConnected => _status == ConnectionStatus.connected;
  TransportService? get currentTransport => _currentTransport;

  ConnectionProvider() {
    _setupTransport(_webSocketService);
    _setupTransport(_usbSerialService);
    _currentTransport = _webSocketService;
  }

  void _setupTransport(TransportService transport) {
    transport.statusStream.listen((ConnectionStatus status) {
      if (transport == _currentTransport) {
        _status = status;
        notifyListeners();
      }
    });
  }

  /// Altera o modo de conexão
  void setConnectionMode(ConnectionMode mode) {
    if (_connectionMode == mode) return;

    // Desconectar do modo atual
    if (_currentTransport != null) {
      _currentTransport!.disconnect();
    }

    _connectionMode = mode;
    // Modo direct e network usam WebSocketService
    // Modo USB usa UsbSerialService
    _currentTransport = (mode == ConnectionMode.network || mode == ConnectionMode.direct)
        ? _webSocketService 
        : _usbSerialService;

    // Atualizar status do novo transporte
    _status = _currentTransport!.status;
    _connectedServer = null;
    notifyListeners();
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
    if (_currentTransport == null) return false;

    _status = ConnectionStatus.connecting;
    notifyListeners();

    // Para modo rede e direto, usar server.address (IP:porta)
    // Para modo USB, usar server.name ou um identificador
    final address = (_connectionMode == ConnectionMode.network || _connectionMode == ConnectionMode.direct)
        ? server.address
        : server.name;

    final success = await _currentTransport!.connect(address, pin: pin);
    
    if (success) {
      _connectedServer = server;
    }
    
    notifyListeners();
    return success;
  }

  Future<bool> connectManually(String address, {int? port, String? pin}) async {
    if (_currentTransport == null) return false;

    _status = ConnectionStatus.connecting;
    notifyListeners();

    // Para modo rede e direto, address deve ser IP:porta
    // Para modo USB, address deve ser nome da porta ou ID do dispositivo
    final isNetworkMode = _connectionMode == ConnectionMode.network || _connectionMode == ConnectionMode.direct;
    final connectAddress = isNetworkMode && port != null
        ? '$address:$port'
        : address;

    final success = await _currentTransport!.connect(connectAddress, pin: pin);
    
    if (success) {
      String serverName;
      if (_connectionMode == ConnectionMode.direct) {
        serverName = 'Servidor Direto';
      } else if (_connectionMode == ConnectionMode.network) {
        serverName = 'Servidor Manual';
      } else {
        serverName = 'Dispositivo USB';
      }

      _connectedServer = ServerInfo(
        id: 'manual_${DateTime.now().millisecondsSinceEpoch}',
        name: serverName,
        ipAddress: isNetworkMode ? address : '',
        port: port ?? 0,
        discoveredAt: DateTime.now(),
      );
    }
    
    notifyListeners();
    return success;
  }

  void sendExecuteCommand(String buttonId) {
    _currentTransport?.sendExecuteCommand(buttonId);
  }

  void disconnect() {
    _currentTransport?.disconnect();
    _connectedServer = null;
    _status = ConnectionStatus.disconnected;
    notifyListeners();
  }

  @override
  void dispose() {
    _discoveryService.dispose();
    _webSocketService.dispose();
    _usbSerialService.dispose();
    super.dispose();
  }
}

