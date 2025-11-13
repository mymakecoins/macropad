import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:package_info_plus/package_info_plus.dart';
import '../services/settings_service.dart';
import '../providers/connection_provider.dart';
import 'connection_mode_screen.dart';

class SettingsScreen extends StatefulWidget {
  const SettingsScreen({super.key});

  @override
  State<SettingsScreen> createState() => _SettingsScreenState();
}

class _SettingsScreenState extends State<SettingsScreen> {
  String _version = '1.0.0';

  @override
  void initState() {
    super.initState();
    _loadVersion();
  }

  Future<void> _loadVersion() async {
    try {
      final packageInfo = await PackageInfo.fromPlatform();
      if (mounted) {
        setState(() {
          _version = packageInfo.version;
        });
      }
    } catch (e) {
      // Ignorar erro
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Configurações'),
      ),
      body: Consumer<SettingsService>(
        builder: (context, settingsService, _) {
          return ListView(
            padding: const EdgeInsets.all(16),
            children: [
              // Seção CONEXÃO
              _buildSectionHeader('CONEXÃO'),
              _buildSwitchTile(
                context,
                title: 'Reconexão automática',
                value: settingsService.autoReconnect,
                onChanged: (value) {
                  settingsService.setAutoReconnect(value);
                },
              ),
              _buildListTile(
                context,
                title: 'Alterar modo de conexão',
                trailing: const Icon(Icons.chevron_right),
                onTap: () {
                  Navigator.push(
                    context,
                    MaterialPageRoute(
                      builder: (_) => const ConnectionModeScreen(),
                    ),
                  );
                },
              ),
              const SizedBox(height: 24),
              // Seção APARÊNCIA
              _buildSectionHeader('APARÊNCIA'),
              _buildListTile(
                context,
                title: 'Tema',
                trailing: _buildThemeSelector(context, settingsService),
                onTap: () => _showThemeSelector(context, settingsService),
              ),
              _buildListTile(
                context,
                title: 'Espaçamento do grid',
                trailing: SizedBox(
                  width: 100,
                  child: Text(
                    '${settingsService.gridSpacing.toInt()}px',
                    style: Theme.of(context).textTheme.bodyMedium,
                    textAlign: TextAlign.end,
                  ),
                ),
                onTap: () {
                  _showGridSpacingDialog(context, settingsService);
                },
              ),
              const SizedBox(height: 24),
              // Seção FEEDBACK
              _buildSectionHeader('FEEDBACK'),
              _buildSwitchTile(
                context,
                title: 'Vibração ao toque',
                value: settingsService.hapticFeedback,
                onChanged: (value) {
                  settingsService.setHapticFeedback(value);
                },
              ),
              _buildSwitchTile(
                context,
                title: 'Som ao toque',
                value: settingsService.soundFeedback,
                onChanged: (value) {
                  settingsService.setSoundFeedback(value);
                },
              ),
              _buildSwitchTile(
                context,
                title: 'Animação de pressionamento',
                value: settingsService.pressAnimation,
                onChanged: (value) {
                  settingsService.setPressAnimation(value);
                },
              ),
              const SizedBox(height: 24),
              // Seção SOBRE
              _buildSectionHeader('SOBRE'),
              _buildListTile(
                context,
                title: 'Versão',
                trailing: Text(
                  _version,
                  style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                        color: Theme.of(context).colorScheme.onSurfaceVariant,
                      ),
                ),
              ),
              _buildListTile(
                context,
                title: 'Desenvolvedor',
                trailing: Text(
                  'Macro Pad Virtual',
                  style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                        color: Theme.of(context).colorScheme.onSurfaceVariant,
                      ),
                ),
              ),
            ],
          );
        },
      ),
    );
  }

  Widget _buildSectionHeader(String title) {
    return Padding(
      padding: const EdgeInsets.only(top: 16, bottom: 8, left: 16),
      child: Text(
        title,
        style: Theme.of(context).textTheme.labelSmall?.copyWith(
              color: Theme.of(context).colorScheme.primary,
              fontWeight: FontWeight.bold,
            ),
      ),
    );
  }

  Widget _buildListTile(
    BuildContext context, {
    required String title,
    Widget? trailing,
    VoidCallback? onTap,
  }) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: ListTile(
        title: Text(title),
        trailing: trailing,
        onTap: onTap,
      ),
    );
  }

  Widget _buildSwitchTile(
    BuildContext context, {
    required String title,
    required bool value,
    required ValueChanged<bool> onChanged,
  }) {
    return Card(
      margin: const EdgeInsets.only(bottom: 8),
      child: SwitchListTile(
        title: Text(title),
        value: value,
        onChanged: onChanged,
      ),
    );
  }

  Widget _buildThemeSelector(BuildContext context, SettingsService settingsService) {
    final currentTheme = settingsService.themeMode;
    String themeText;
    switch (currentTheme) {
      case ThemeMode.light:
        themeText = 'Claro';
        break;
      case ThemeMode.dark:
        themeText = 'Escuro';
        break;
      case ThemeMode.system:
        themeText = 'Sistema';
        break;
    }

    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(
          themeText,
          style: Theme.of(context).textTheme.bodyMedium,
        ),
        const SizedBox(width: 8),
        const Icon(Icons.chevron_right, size: 20),
      ],
    );
  }

  void _showThemeSelector(BuildContext context, SettingsService settingsService) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Selecionar Tema'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            RadioListTile<ThemeMode>(
              title: const Text('Claro'),
              value: ThemeMode.light,
              groupValue: settingsService.themeMode,
              onChanged: (value) {
                if (value != null) {
                  settingsService.setThemeMode(value);
                  Navigator.of(context).pop();
                }
              },
            ),
            RadioListTile<ThemeMode>(
              title: const Text('Escuro'),
              value: ThemeMode.dark,
              groupValue: settingsService.themeMode,
              onChanged: (value) {
                if (value != null) {
                  settingsService.setThemeMode(value);
                  Navigator.of(context).pop();
                }
              },
            ),
            RadioListTile<ThemeMode>(
              title: const Text('Sistema'),
              value: ThemeMode.system,
              groupValue: settingsService.themeMode,
              onChanged: (value) {
                if (value != null) {
                  settingsService.setThemeMode(value);
                  Navigator.of(context).pop();
                }
              },
            ),
          ],
        ),
      ),
    );
  }

  void _showGridSpacingDialog(BuildContext context, SettingsService settingsService) {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Espaçamento do Grid'),
        content: StatefulBuilder(
          builder: (context, setState) {
            return Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text('${settingsService.gridSpacing.toInt()}px'),
                Slider(
                  value: settingsService.gridSpacing,
                  min: 4,
                  max: 24,
                  divisions: 10,
                  label: '${settingsService.gridSpacing.toInt()}px',
                  onChanged: (value) {
                    setState(() {
                      settingsService.setGridSpacing(value);
                    });
                  },
                ),
              ],
            );
          },
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(),
            child: const Text('OK'),
          ),
        ],
      ),
    );
  }
}

