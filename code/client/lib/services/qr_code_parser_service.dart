import 'dart:convert';
import '../models/qr_code_pairing_data.dart';

/// Serviço para parsing e validação de dados do QR Code
class QrCodeParserService {
  /// Parse do JSON do QR Code para QrCodePairingData
  /// 
  /// Retorna null se o JSON for inválido ou os dados não forem válidos
  QrCodePairingData? parseQrCodeData(String jsonString) {
    try {
      final json = jsonDecode(jsonString) as Map<String, dynamic>;
      final data = QrCodePairingData.fromJson(json);
      
      if (!data.isValid()) {
        return null;
      }
      
      return data;
    } catch (e) {
      return null;
    }
  }

  /// Valida se uma string é um JSON válido de pareamento
  bool isValidQrCodeJson(String jsonString) {
    try {
      final json = jsonDecode(jsonString) as Map<String, dynamic>;
      
      // Verificar tipo
      if (json['type'] != 'MACRO_PAD_PAIRING') {
        return false;
      }
      
      // Verificar estrutura básica
      if (!json.containsKey('server') || !json.containsKey('pairing')) {
        return false;
      }
      
      return true;
    } catch (e) {
      return false;
    }
  }

  /// Extrai mensagem de erro apropriada baseada no problema encontrado
  String? getErrorMessage(String jsonString) {
    try {
      final json = jsonDecode(jsonString) as Map<String, dynamic>;
      
      // Verificar tipo
      if (json['type'] != 'MACRO_PAD_PAIRING') {
        return 'QR Code inválido: tipo desconhecido';
      }
      
      // Verificar estrutura
      if (!json.containsKey('server')) {
        return 'QR Code inválido: informações do servidor ausentes';
      }
      
      if (!json.containsKey('pairing')) {
        return 'QR Code inválido: informações de pareamento ausentes';
      }
      
      // Tentar parse completo
      final data = QrCodePairingData.fromJson(json);
      
      if (!data.server.isValid()) {
        return 'QR Code inválido: informações do servidor inválidas';
      }
      
      if (!data.pairing.isValid()) {
        if (data.pairing.isExpired()) {
          return 'QR Code expirado. Por favor, gere um novo QR Code no servidor.';
        }
        return 'QR Code inválido: informações de pareamento inválidas';
      }
      
      return null; // Sem erros
    } catch (e) {
      return 'QR Code inválido: formato não reconhecido';
    }
  }
}






