import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../models/connection_status.dart';
import '../models/server_info.dart';
import 'manual_connection_screen.dart';
import 'direct_connection_screen.dart';
import 'qr_code_scanner_screen.dart';

class DiscoveryScreen extends StatefulWidget {
  const DiscoveryScreen({super.key});

  @override
  State<DiscoveryScreen> createState() => _DiscoveryScreenState();
}

class _DiscoveryScreenState extends State<DiscoveryScreen> {
  ConnectionProvider? _connectionProvider;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      _connectionProvider = context.read<ConnectionProvider>();
      _connectionProvider?.startDiscovery();
    });
  }

  @override
  void dispose() {
    _connectionProvider?.stopDiscovery();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Conectar ao Servidor'),
        actions: [
          IconButton(
            icon: const Icon(Icons.qr_code_scanner),
            onPressed: () async {
              final result = await Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => const QrCodeScannerScreen(),
                ),
              );
              if (result == true && context.mounted) {
                // Se conectou com sucesso, pode navegar para tela principal
                Navigator.of(context).pop();
              }
            },
            tooltip: 'Escanear QR Code',
          ),
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () {
              context.read<ConnectionProvider>().stopDiscovery();
              context.read<ConnectionProvider>().startDiscovery();
            },
            tooltip: 'Atualizar',
          ),
          IconButton(
            icon: const Icon(Icons.settings_ethernet),
            onPressed: () {
              Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => const DirectConnectionScreen(),
                ),
              );
            },
            tooltip: 'Conexão Direta',
          ),
          IconButton(
            icon: const Icon(Icons.settings),
            onPressed: () {
              Navigator.push(
                context,
                MaterialPageRoute(
                  builder: (_) => const ManualConnectionScreen(),
                ),
              );
            },
            tooltip: 'Conexão Manual',
          ),
        ],
      ),
      body: Consumer<ConnectionProvider>(
        builder: (context, connectionProvider, _) {
          final status = connectionProvider.status;
          final servers = connectionProvider.discoveredServers;

          if (status == ConnectionStatus.discovering) {
            return const Center(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  CircularProgressIndicator(),
                  SizedBox(height: 16),
                  Text('Descobrindo servidores na rede...'),
                ],
              ),
            );
          }

          if (servers.isEmpty) {
            return Center(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Icon(
                    Icons.wifi_off,
                    size: 64,
                    color: Theme.of(context).colorScheme.onSurfaceVariant,
                  ),
                  const SizedBox(height: 16),
                  Text(
                    'Nenhum servidor encontrado',
                    style: Theme.of(context).textTheme.titleLarge,
                  ),
                  const SizedBox(height: 8),
                  Text(
                    'Certifique-se de que o servidor está rodando\nna mesma rede Wi-Fi',
                    textAlign: TextAlign.center,
                    style: Theme.of(context).textTheme.bodyMedium,
                  ),
                  const SizedBox(height: 24),
                  FilledButton.icon(
                    onPressed: () async {
                      final result = await Navigator.push(
                        context,
                        MaterialPageRoute(
                          builder: (_) => const QrCodeScannerScreen(),
                        ),
                      );
                      if (result == true && context.mounted) {
                        Navigator.of(context).pop();
                      }
                    },
                    icon: const Icon(Icons.qr_code_scanner),
                    label: const Text('Escanear QR Code'),
                  ),
                  const SizedBox(height: 12),
                  FilledButton.icon(
                    onPressed: () {
                      connectionProvider.stopDiscovery();
                      connectionProvider.startDiscovery();
                    },
                    icon: const Icon(Icons.refresh),
                    label: const Text('Tentar Novamente'),
                  ),
                  const SizedBox(height: 12),
                  FilledButton.icon(
                    onPressed: () {
                      Navigator.push(
                        context,
                        MaterialPageRoute(
                          builder: (_) => const DirectConnectionScreen(),
                        ),
                      );
                    },
                    icon: const Icon(Icons.settings_ethernet),
                    label: const Text('Conectar por IP'),
                  ),
                  const SizedBox(height: 12),
                  OutlinedButton.icon(
                    onPressed: () {
                      Navigator.push(
                        context,
                        MaterialPageRoute(
                          builder: (_) => const ManualConnectionScreen(),
                        ),
                      );
                    },
                    icon: const Icon(Icons.settings),
                    label: const Text('Conexão Manual'),
                  ),
                ],
              ),
            );
          }

          return ListView.builder(
            padding: const EdgeInsets.all(16),
            itemCount: servers.length,
            itemBuilder: (context, index) {
              final server = servers[index];
              return Card(
                margin: const EdgeInsets.only(bottom: 8),
                child: ListTile(
                  leading: const Icon(Icons.computer),
                  title: Text(server.name),
                  subtitle: Text('${server.ipAddress}:${server.port}'),
                  trailing: const Icon(Icons.chevron_right),
                  onTap: () => _connectToServer(context, server),
                ),
              );
            },
          );
        },
      ),
    );
  }

  Future<void> _connectToServer(BuildContext context, ServerInfo server) async {
    // TODO: Implementar diálogo de PIN quando necessário
    final connectionProvider = context.read<ConnectionProvider>();
    final success = await connectionProvider.connectToServer(server);

    if (context.mounted) {
      if (success) {
        // Retornar true para indicar conexão bem-sucedida
        Navigator.of(context).pop(true);
      } else {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Falha ao conectar ao servidor'),
          ),
        );
      }
    }
  }
}

