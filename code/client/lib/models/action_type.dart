import 'package:flutter/material.dart';

enum ActionType {
  keyboardShortcut,
  text,
  systemCommand,
  delay,
  navigateToPage,
}

extension ActionTypeExtension on ActionType {
  String get displayName {
    switch (this) {
      case ActionType.keyboardShortcut:
        return 'Atalho de Teclado';
      case ActionType.text:
        return 'Texto';
      case ActionType.systemCommand:
        return 'Comando do Sistema';
      case ActionType.delay:
        return 'Pausa';
      case ActionType.navigateToPage:
        return 'Navegar para Página';
    }
  }

  IconData get icon {
    switch (this) {
      case ActionType.keyboardShortcut:
        return Icons.keyboard;
      case ActionType.text:
        return Icons.text_fields;
      case ActionType.systemCommand:
        return Icons.terminal;
      case ActionType.delay:
        return Icons.timer;
      case ActionType.navigateToPage:
        return Icons.folder;
    }
  }
}

