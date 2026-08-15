/// Modelo de dados contidos no QR Code de pareamento
class QrCodePairingData {
  final String type;
  final String version;
  final ServerInfo server;
  final PairingInfo pairing;

  QrCodePairingData({
    required this.type,
    required this.version,
    required this.server,
    required this.pairing,
  });

  factory QrCodePairingData.fromJson(Map<String, dynamic> json) {
    return QrCodePairingData(
      type: json['type'] as String? ?? '',
      version: json['version'] as String? ?? '',
      server: ServerInfo.fromJson(json['server'] as Map<String, dynamic>),
      pairing: PairingInfo.fromJson(json['pairing'] as Map<String, dynamic>),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'type': type,
      'version': version,
      'server': server.toJson(),
      'pairing': pairing.toJson(),
    };
  }

  /// Valida se os dados do QR Code são válidos
  bool isValid() {
    if (type != 'MACRO_PAD_PAIRING') return false;
    if (version.isEmpty) return false;
    if (!server.isValid()) return false;
    if (!pairing.isValid()) return false;
    return true;
  }
}

class ServerInfo {
  final String id;
  final String name;
  final String ip;
  final int port;

  ServerInfo({
    required this.id,
    required this.name,
    required this.ip,
    required this.port,
  });

  factory ServerInfo.fromJson(Map<String, dynamic> json) {
    return ServerInfo(
      id: json['id'] as String? ?? '',
      name: json['name'] as String? ?? '',
      ip: json['ip'] as String? ?? '',
      port: (json['port'] as num?)?.toInt() ?? 0,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'name': name,
      'ip': ip,
      'port': port,
    };
  }

  bool isValid() {
    if (id.isEmpty) return false;
    if (name.isEmpty) return false;
    if (ip.isEmpty) return false;
    if (port <= 0 || port > 65535) return false;
    return true;
  }

  /// Retorna o endereço formatado do servidor (IP:Porta)
  String get formattedAddress => '$ip:$port';
}

class PairingInfo {
  final String pin;
  final String expiresAt;

  PairingInfo({
    required this.pin,
    required this.expiresAt,
  });

  factory PairingInfo.fromJson(Map<String, dynamic> json) {
    return PairingInfo(
      pin: json['pin'] as String? ?? '',
      expiresAt: json['expiresAt'] as String? ?? '',
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'pin': pin,
      'expiresAt': expiresAt,
    };
  }

  bool isValid() {
    if (pin.isEmpty || pin.length != 6) return false;
    if (expiresAt.isEmpty) return false;
    
    // Verificar se o PIN contém apenas dígitos
    if (!RegExp(r'^\d{6}$').hasMatch(pin)) return false;
    
    // Verificar se não expirou
    try {
      final expiration = DateTime.parse(expiresAt);
      if (expiration.isBefore(DateTime.now())) return false;
    } catch (e) {
      return false;
    }
    
    return true;
  }

  /// Verifica se o PIN expirou
  bool isExpired() {
    try {
      final expiration = DateTime.parse(expiresAt);
      return expiration.isBefore(DateTime.now());
    } catch (e) {
      return true;
    }
  }
}






