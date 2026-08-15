enum ConnectionMode {
  network,
  usb,
  direct,
}

extension ConnectionModeExtension on ConnectionMode {
  String get displayName {
    switch (this) {
      case ConnectionMode.network:
        return 'Rede';
      case ConnectionMode.usb:
        return 'USB';
      case ConnectionMode.direct:
        return 'Direto';
    }
  }

  String get description {
    switch (this) {
      case ConnectionMode.network:
        return 'Conexão via rede (WiFi/LAN)';
      case ConnectionMode.usb:
        return 'Conexão via cabo USB';
      case ConnectionMode.direct:
        return 'Conexão direta por endereço IP';
    }
  }
}

