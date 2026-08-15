import 'dart:async';
import '../models/connection_status.dart';

/// Interface abstrata para serviços de transporte de comunicação
/// Permite múltiplos modos de conexão (WebSocket, USB Serial, etc.)
abstract class TransportService {
  /// Nome do transporte (ex: "WebSocket", "USB Serial")
  String get transportName;

  /// Stream de status da conexão
  Stream<ConnectionStatus> get statusStream;

  /// Stream de mensagens recebidas
  Stream<Map<String, dynamic>> get messageStream;

  /// Status atual da conexão
  ConnectionStatus get status;

  /// Indica se está conectado
  bool get isConnected => status == ConnectionStatus.connected;

  /// Conecta ao servidor
  /// 
  /// [address] - Endereço do servidor (IP:porta para WebSocket, nome da porta para USB)
  /// [pin] - PIN de pareamento opcional
  /// Retorna true se a conexão foi iniciada com sucesso
  Future<bool> connect(String address, {String? pin});

  /// Desconecta do servidor
  void disconnect();

  /// Envia uma mensagem para o servidor
  void sendMessage(Map<String, dynamic> message);

  /// Envia um comando de execução de macro
  void sendExecuteCommand(String buttonId);

  /// Libera recursos
  void dispose();
}






