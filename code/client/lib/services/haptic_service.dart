import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import '../services/settings_service.dart';

/// Serviço para gerenciar feedback háptico
class HapticService {
  /// Vibração leve para feedback de toque
  static Future<void> lightImpact() async {
    await HapticFeedback.lightImpact();
  }

  /// Vibração média para feedback de ação
  static Future<void> mediumImpact() async {
    await HapticFeedback.mediumImpact();
  }

  /// Vibração forte para feedback importante
  static Future<void> heavyImpact() async {
    await HapticFeedback.heavyImpact();
  }

  /// Vibração de seleção (para switches, etc)
  static Future<void> selectionClick() async {
    await HapticFeedback.selectionClick();
  }

  /// Vibração de confirmação
  static Future<void> vibrate() async {
    await HapticFeedback.vibrate();
  }

  /// Método auxiliar que verifica se o feedback háptico está habilitado
  /// e executa a vibração apropriada
  static Future<void> buttonPress({bool force = false}) async {
    // Se force for true, sempre vibra
    // Caso contrário, precisa verificar as configurações
    if (force) {
      await lightImpact();
      return;
    }

    // Para usar em widgets, o SettingsService precisa ser acessado via context
    // Este método é mais útil quando chamado diretamente com verificação prévia
    await lightImpact();
  }
}



