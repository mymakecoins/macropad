class AppConfig {
  // Configuração padrão do servidor WebSocket
  static const String defaultServerHost = 'localhost';
  static const int defaultServerPort = 8766;
  static const String defaultServerAddress = '$defaultServerHost:$defaultServerPort';
  
  // URL completa do WebSocket padrão
  static const String defaultWebSocketUrl = 'ws://$defaultServerAddress';
  
  // Porta de descoberta (não alterar)
  static const int discoveryPort = 8765;
}

