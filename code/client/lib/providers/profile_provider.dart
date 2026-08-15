import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'dart:convert';
import '../models/profile.dart';
import '../models/page_config.dart';
import '../models/button_config.dart';

class ProfileProvider extends ChangeNotifier {
  static const String _profilesKey = 'macropad_profiles';
  static const String _currentProfileKey = 'macropad_current_profile';

  List<Profile> _profiles = [];
  String? _currentProfileId;

  List<Profile> get profiles => _profiles;
  Profile? get currentProfile {
    if (_currentProfileId == null && _profiles.isNotEmpty) {
      _currentProfileId = _profiles.first.id;
    }
    return _profiles.firstWhere(
      (p) => p.id == _currentProfileId,
      orElse: () => _profiles.isNotEmpty ? _profiles.first : _createDefaultProfile(),
    );
  }

  ProfileProvider() {
    _loadProfiles();
  }

  Future<void> _loadProfiles() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final profilesJson = prefs.getString(_profilesKey);
      final currentId = prefs.getString(_currentProfileKey);

      if (profilesJson != null) {
        final List<dynamic> decoded = jsonDecode(profilesJson);
        _profiles = decoded.map((e) => Profile.fromJson(e as Map<String, dynamic>)).toList();
      } else {
        // Criar perfil padrão se não houver nenhum
        _profiles = [_createDefaultProfile()];
      }

      _currentProfileId = currentId;
      notifyListeners();
    } catch (e) {
      _profiles = [_createDefaultProfile()];
      notifyListeners();
    }
  }

  Future<void> _saveProfiles() async {
    try {
      final prefs = await SharedPreferences.getInstance();
      final profilesJson = jsonEncode(_profiles.map((p) => p.toJson()).toList());
      await prefs.setString(_profilesKey, profilesJson);
      if (_currentProfileId != null) {
        await prefs.setString(_currentProfileKey, _currentProfileId!);
      }
    } catch (e) {
      // Erro ao salvar
    }
  }

  Profile _createDefaultProfile() {
    return Profile(
      id: DateTime.now().millisecondsSinceEpoch.toString(),
      name: 'Perfil Padrão',
      description: 'Meu primeiro perfil',
      pages: [
        PageConfig(
          id: DateTime.now().millisecondsSinceEpoch.toString(),
          name: 'Página 1',
          rows: 3,
          columns: 3,
          buttons: List.generate(9, (index) => ButtonConfig(
            id: 'btn_$index',
            label: 'Botão ${index + 1}',
          )),
        ),
      ],
    );
  }

  Future<void> addProfile(Profile profile) async {
    _profiles.add(profile);
    await _saveProfiles();
    notifyListeners();
  }

  Future<void> updateProfile(Profile profile) async {
    final index = _profiles.indexWhere((p) => p.id == profile.id);
    if (index != -1) {
      _profiles[index] = profile;
      await _saveProfiles();
      notifyListeners();
    }
  }

  Future<void> deleteProfile(String profileId) async {
    _profiles.removeWhere((p) => p.id == profileId);
    if (_currentProfileId == profileId && _profiles.isNotEmpty) {
      _currentProfileId = _profiles.first.id;
    }
    await _saveProfiles();
    notifyListeners();
  }

  Future<void> setCurrentProfile(String profileId) async {
    if (_profiles.any((p) => p.id == profileId)) {
      _currentProfileId = profileId;
      await _saveProfiles();
      notifyListeners();
    }
  }

  Future<void> addPageToCurrentProfile(PageConfig page) async {
    final profile = currentProfile;
    if (profile != null) {
      final updatedPages = [...profile.pages, page];
      await updateProfile(profile.copyWith(pages: updatedPages));
    }
  }

  Future<void> updatePageInCurrentProfile(PageConfig page) async {
    final profile = currentProfile;
    if (profile != null) {
      final updatedPages = profile.pages.map((p) => p.id == page.id ? page : p).toList();
      await updateProfile(profile.copyWith(pages: updatedPages));
    }
  }

  Future<void> setCurrentPage(String pageId) async {
    final profile = currentProfile;
    if (profile != null) {
      await updateProfile(profile.copyWith(currentPageId: pageId));
    }
  }
}

