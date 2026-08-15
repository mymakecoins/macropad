import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../providers/v3_connection_provider.dart';
import '../providers/profile_provider.dart';
import '../services/settings_service.dart';
import '../widgets/macro_button.dart';
import '../widgets/connection_status_indicator.dart';
import 'button_config_screen.dart';
import 'settings_screen.dart';
import 'profiles_screen.dart';
import 'connection_mode_screen.dart';

class GridScreen extends StatefulWidget {
  const GridScreen({super.key});

  @override
  State<GridScreen> createState() => _GridScreenState();
}

class _GridScreenState extends State<GridScreen> {
  final PageController _pageController = PageController();

  @override
  void dispose() {
    _pageController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      drawer: _buildDrawer(context),
      appBar: AppBar(
        leading: Builder(
          builder: (context) => IconButton(
            icon: const Icon(Icons.menu),
            onPressed: () => Scaffold.of(context).openDrawer(),
          ),
        ),
        title: Consumer<ProfileProvider>(
          builder: (context, profileProvider, _) {
            final profile = profileProvider.currentProfile;
            final page = profile?.getCurrentPage();
            final currentPageIndex = profile?.pages.indexWhere(
                  (p) => p.id == page?.id,
                ) ??
                -1;
            final totalPages = profile?.pages.length ?? 0;

            return Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(profile?.name ?? 'Macro Pad'),
                if (totalPages > 1)
                  Text(
                    'Página ${currentPageIndex + 1} de $totalPages',
                    style: Theme.of(context).textTheme.bodySmall,
                  ),
              ],
            );
          },
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.settings),
            onPressed: () {
              Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => const SettingsScreen(),
                ),
              );
            },
          ),
        ],
      ),
      body: Column(
        children: [
          const ConnectionStatusIndicator(),
          Expanded(
            child: Consumer<ProfileProvider>(
              builder: (context, profileProvider, _) {
                final profile = profileProvider.currentProfile;
                final pages = profile?.pages ?? [];

                if (pages.isEmpty) {
                  return const Center(
                    child: Text('Nenhuma página configurada'),
                  );
                }

                return PageView.builder(
                  controller: _pageController,
                  itemCount: pages.length,
                  onPageChanged: (index) {
                    if (index < pages.length) {
                      profileProvider.setCurrentPage(pages[index].id);
                    }
                  },
                  itemBuilder: (context, pageIndex) {
                    final page = pages[pageIndex];
                    final settingsService = context.watch<SettingsService>();

                    return GridView.builder(
                      padding: EdgeInsets.all(settingsService.gridSpacing),
                      gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                        crossAxisCount: page.columns,
                        crossAxisSpacing: settingsService.gridSpacing,
                        mainAxisSpacing: settingsService.gridSpacing,
                        childAspectRatio: 1.0,
                      ),
                      itemCount: page.rows * page.columns,
                      itemBuilder: (context, index) {
                        final row = index ~/ page.columns;
                        final col = index % page.columns;
                        final button = page.getButtonAt(row, col);

                        return GestureDetector(
                          onLongPress: () {
                            // Abrir configuração do botão ao pressionar e segurar
                            Navigator.push(
                              context,
                              MaterialPageRoute(
                                builder: (_) => ButtonConfigScreen(
                                  buttonConfig: button,
                                  row: row,
                                  column: col,
                                  pageId: page.id,
                                ),
                              ),
                            ).then((saved) {
                              if (saved == true) {
                                setState(() {});
                              }
                            });
                          },
                          child: MacroButton(
                            buttonConfig: button,
                            onTap: () {
                              if (button != null) {
                                // Verificar se é navegação para página
                                if (button.targetPageId != null) {
                                  profileProvider.setCurrentPage(button.targetPageId!);
                                  // Navegar para a página no PageView
                                  final targetPageIndex = pages.indexWhere(
                                    (p) => p.id == button.targetPageId,
                                  );
                                  if (targetPageIndex != -1) {
                                    _pageController.animateToPage(
                                      targetPageIndex,
                                      duration: const Duration(milliseconds: 300),
                                      curve: Curves.easeInOut,
                                    );
                                  }
                                } else {
                                  // Executar macro
                                  final v3Provider = context.read<V3ConnectionProvider>();
                                  if (v3Provider.status != V3ConnectionStatus.disconnected) {
                                    final success = v3Provider.executeMacro(button.id);
                                    if (!success && v3Provider.notificationMessage != null) {
                                      ScaffoldMessenger.of(context).hideCurrentSnackBar();
                                      ScaffoldMessenger.of(context).showSnackBar(
                                        SnackBar(
                                          content: Text(v3Provider.notificationMessage!),
                                          duration: const Duration(seconds: 2),
                                          backgroundColor: v3Provider.isOffline ? Colors.orange.shade800 : Colors.red.shade800,
                                        ),
                                      );
                                    }
                                  } else {
                                    final connectionProvider = context.read<ConnectionProvider>();
                                    connectionProvider.sendExecuteCommand(button.id);
                                  }

                                  // Feedback háptico se habilitado
                                  final settingsService = context.read<SettingsService>();
                                  if (settingsService.hapticFeedback) {
                                    HapticFeedback.lightImpact();
                                  }
                                }
                              } else {
                                // Botão vazio - abrir configuração
                                Navigator.push(
                                  context,
                                  MaterialPageRoute(
                                    builder: (_) => ButtonConfigScreen(
                                      row: row,
                                      column: col,
                                      pageId: page.id,
                                    ),
                                  ),
                                ).then((saved) {
                                  if (saved == true) {
                                    setState(() {});
                                  }
                                });
                              }
                            },
                          ),
                        );
                      },
                    );
                  },
                );
              },
            ),
          ),
          // Footer com navegação
          Consumer<ProfileProvider>(
            builder: (context, profileProvider, _) {
              final profile = profileProvider.currentProfile;
              final pages = profile?.pages ?? [];
              final currentPage = profile?.getCurrentPage();
              final currentPageIndex = pages.indexWhere(
                    (p) => p.id == currentPage?.id,
                  ) >=
                  0
                  ? pages.indexWhere((p) => p.id == currentPage?.id)
                  : 0;

              return Container(
                padding: const EdgeInsets.symmetric(vertical: 8),
                decoration: BoxDecoration(
                  color: Theme.of(context).colorScheme.surface,
                  border: Border(
                    top: BorderSide(
                      color: Theme.of(context).colorScheme.outlineVariant,
                    ),
                  ),
                ),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.spaceAround,
                  children: [
                    IconButton(
                      icon: const Icon(Icons.layers),
                      onPressed: () {
                        Navigator.push(
                          context,
                          MaterialPageRoute(
                            builder: (_) => const ProfilesScreen(),
                          ),
                        );
                      },
                      tooltip: 'Perfis',
                    ),
                    if (pages.length > 1)
                      Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 16,
                          vertical: 8,
                        ),
                        decoration: BoxDecoration(
                          color: Theme.of(context).colorScheme.primaryContainer,
                          borderRadius: BorderRadius.circular(20),
                        ),
                        child: Text(
                          '${currentPageIndex + 1}/${pages.length}',
                          style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                                fontWeight: FontWeight.bold,
                              ),
                        ),
                      ),
                    IconButton(
                      icon: const Icon(Icons.settings),
                      onPressed: () {
                        Navigator.push(
                          context,
                          MaterialPageRoute(
                            builder: (_) => const SettingsScreen(),
                          ),
                        );
                      },
                      tooltip: 'Configurações',
                    ),
                  ],
                ),
              );
            },
          ),
        ],
      ),
    );
  }

  Widget _buildDrawer(BuildContext context) {
    return Drawer(
      child: ListView(
        padding: EdgeInsets.zero,
        children: [
          DrawerHeader(
            decoration: BoxDecoration(
              color: Theme.of(context).colorScheme.primaryContainer,
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisAlignment: MainAxisAlignment.end,
              children: [
                Icon(
                  Icons.grid_view,
                  size: 48,
                  color: Theme.of(context).colorScheme.onPrimaryContainer,
                ),
                const SizedBox(height: 8),
                Text(
                  'Macro Pad Virtual',
                  style: Theme.of(context).textTheme.titleLarge?.copyWith(
                        color: Theme.of(context).colorScheme.onPrimaryContainer,
                        fontWeight: FontWeight.bold,
                      ),
                ),
              ],
            ),
          ),
          Consumer<ProfileProvider>(
            builder: (context, profileProvider, _) {
              final profile = profileProvider.currentProfile;
              return ListTile(
                leading: const Icon(Icons.person),
                title: const Text('Perfil Atual'),
                subtitle: Text(profile?.name ?? 'Nenhum'),
                trailing: const Icon(Icons.chevron_right),
                onTap: () {
                  Navigator.pop(context);
                  Navigator.push(
                    context,
                    MaterialPageRoute(
                      builder: (_) => const ProfilesScreen(),
                    ),
                  );
                },
              );
            },
          ),
          const Divider(),
          ListTile(
            leading: const Icon(Icons.layers),
            title: const Text('Gerenciar Perfis'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () {
              Navigator.pop(context);
              Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => const ProfilesScreen(),
                ),
              );
            },
          ),
          ListTile(
            leading: const Icon(Icons.settings),
            title: const Text('Configurações'),
            trailing: const Icon(Icons.chevron_right),
            onTap: () {
              Navigator.pop(context);
              Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => const SettingsScreen(),
                ),
              );
            },
          ),
          const Divider(),
          Consumer<ConnectionProvider>(
            builder: (context, connectionProvider, _) {
              final isConnected = connectionProvider.isConnected;
              return ListTile(
                leading: Icon(
                  isConnected ? Icons.link_off : Icons.link,
                ),
                title: Text(isConnected ? 'Desconectar' : 'Conectar'),
                onTap: () {
                  Navigator.pop(context);
                  if (isConnected) {
                    connectionProvider.disconnect();
                  } else {
                    Navigator.pushReplacement(
                      context,
                      MaterialPageRoute(
                        builder: (_) => const ConnectionModeScreen(),
                      ),
                    );
                  }
                },
              );
            },
          ),
          const Divider(),
          ListTile(
            leading: const Icon(Icons.info),
            title: const Text('Sobre'),
            onTap: () {
              Navigator.pop(context);
              showAboutDialog(
                context: context,
                applicationName: 'Macro Pad Virtual',
                applicationVersion: '1.0.0',
                applicationIcon: const Icon(Icons.grid_view),
              );
            },
          ),
        ],
      ),
    );
  }
}

