import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../providers/profile_provider.dart';
import '../models/connection_status.dart';
import '../widgets/macro_button.dart';
import '../widgets/connection_status_indicator.dart';

class GridScreen extends StatelessWidget {
  const GridScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Consumer<ProfileProvider>(
          builder: (context, profileProvider, _) {
            final profile = profileProvider.currentProfile;
            return Text(profile?.name ?? 'Macro Pad');
          },
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.settings),
            onPressed: () {
              // TODO: Navegar para tela de configurações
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
                final page = profile?.getCurrentPage();

                if (page == null) {
                  return const Center(
                    child: Text('Nenhuma página configurada'),
                  );
                }

                return GridView.builder(
                  padding: const EdgeInsets.all(16),
                  gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                    crossAxisCount: page.columns,
                    crossAxisSpacing: 8,
                    mainAxisSpacing: 8,
                    childAspectRatio: 1.0,
                  ),
                  itemCount: page.rows * page.columns,
                  itemBuilder: (context, index) {
                    final row = index ~/ page.columns;
                    final col = index % page.columns;
                    final button = page.getButtonAt(row, col);

                    return MacroButton(
                      buttonConfig: button,
                      onTap: () {
                        if (button != null) {
                          // Verificar se é navegação para página
                          if (button.targetPageId != null) {
                            profileProvider.setCurrentPage(button.targetPageId!);
                          } else {
                            // Executar macro
                            context.read<ConnectionProvider>().sendExecuteCommand(button.id);
                          }
                        }
                      },
                    );
                  },
                );
              },
            ),
          ),
        ],
      ),
      bottomNavigationBar: NavigationBar(
        destinations: const [
          NavigationDestination(
            icon: Icon(Icons.grid_view),
            label: 'Grid',
          ),
          NavigationDestination(
            icon: Icon(Icons.folder),
            label: 'Perfis',
          ),
          NavigationDestination(
            icon: Icon(Icons.settings),
            label: 'Configurações',
          ),
        ],
        selectedIndex: 0,
        onDestinationSelected: (index) {
          // TODO: Implementar navegação
        },
      ),
    );
  }
}

