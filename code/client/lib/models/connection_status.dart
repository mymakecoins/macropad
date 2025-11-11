enum ConnectionStatus {
  disconnected,
  discovering,
  connecting,
  connected,
  error,
}

extension ConnectionStatusExtension on ConnectionStatus {
  String get displayName {
    switch (this) {
      case ConnectionStatus.disconnected:
        return 'Desconectado';
      case ConnectionStatus.discovering:
        return 'Descobrindo...';
      case ConnectionStatus.connecting:
        return 'Conectando...';
      case ConnectionStatus.connected:
        return 'Conectado';
      case ConnectionStatus.error:
        return 'Erro';
    }
  }

  bool get isConnected => this == ConnectionStatus.connected;
  bool get isConnecting => 
      this == ConnectionStatus.discovering || 
      this == ConnectionStatus.connecting;
}

