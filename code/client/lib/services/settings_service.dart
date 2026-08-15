import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';

class SettingsService extends ChangeNotifier {
  static const String _keyAutoReconnect = 'settings_auto_reconnect';
  static const String _keyThemeMode = 'settings_theme_mode';
  static const String _keyGridSpacing = 'settings_grid_spacing';
  static const String _keyHapticFeedback = 'settings_haptic_feedback';
  static const String _keySoundFeedback = 'settings_sound_feedback';
  static const String _keyPressAnimation = 'settings_press_animation';

  bool _autoReconnect = true;
  ThemeMode _themeMode = ThemeMode.system;
  double _gridSpacing = 8.0;
  bool _hapticFeedback = true;
  bool _soundFeedback = false;
  bool _pressAnimation = true;

  bool get autoReconnect => _autoReconnect;
  ThemeMode get themeMode => _themeMode;
  double get gridSpacing => _gridSpacing;
  bool get hapticFeedback => _hapticFeedback;
  bool get soundFeedback => _soundFeedback;
  bool get pressAnimation => _pressAnimation;

  SettingsService() {
    _loadSettings();
  }

  Future<void> _loadSettings() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      
      _autoReconnect = prefs.getBool(_keyAutoReconnect) ?? true;
      
      final themeModeString = prefs.getString(_keyThemeMode);
      if (themeModeString != null) {
        _themeMode = ThemeMode.values.firstWhere(
          (e) => e.toString() == 'ThemeMode.$themeModeString',
          orElse: () => ThemeMode.system,
        );
      }
      
      _gridSpacing = prefs.getDouble(_keyGridSpacing) ?? 8.0;
      _hapticFeedback = prefs.getBool(_keyHapticFeedback) ?? true;
      _soundFeedback = prefs.getBool(_keySoundFeedback) ?? false;
      _pressAnimation = prefs.getBool(_keyPressAnimation) ?? true;
      
      notifyListeners();
    } catch (e) {
      // Usar valores padrão em caso de erro
    }
  }

  Future<void> setAutoReconnect(bool value) async {
    _autoReconnect = value;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setBool(_keyAutoReconnect, value);
    notifyListeners();
  }

  Future<void> setThemeMode(ThemeMode mode) async {
    _themeMode = mode;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_keyThemeMode, mode.toString().split('.').last);
    notifyListeners();
  }

  Future<void> setGridSpacing(double value) async {
    _gridSpacing = value;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setDouble(_keyGridSpacing, value);
    notifyListeners();
  }

  Future<void> setHapticFeedback(bool value) async {
    _hapticFeedback = value;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setBool(_keyHapticFeedback, value);
    notifyListeners();
  }

  Future<void> setSoundFeedback(bool value) async {
    _soundFeedback = value;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setBool(_keySoundFeedback, value);
    notifyListeners();
  }

  Future<void> setPressAnimation(bool value) async {
    _pressAnimation = value;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setBool(_keyPressAnimation, value);
    notifyListeners();
  }
}

