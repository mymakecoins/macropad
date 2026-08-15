class ServerInfo {
  final String id;
  final String name;
  final String ipAddress;
  final int port;
  final DateTime discoveredAt;

  ServerInfo({
    required this.id,
    required this.name,
    required this.ipAddress,
    required this.port,
    required this.discoveredAt,
  });

  factory ServerInfo.fromJson(Map<String, dynamic> json) {
    return ServerInfo(
      id: json['id'] as String,
      name: json['name'] as String,
      ipAddress: json['ip'] as String,
      port: json['port'] as int,
      discoveredAt: DateTime.now(),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'name': name,
      'ip': ipAddress,
      'port': port,
    };
  }

  String get address => '$ipAddress:$port';
}

