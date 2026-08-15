import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../widgets/connection_status_indicator.dart';
import 'qr_code_scanner_screen.dart';
import 'discovery_screen.dart';
import 'direct_connection_screen.dart';

class ConnectionModeScreen extends StatelessWidget {
  const ConnectionModeScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Modo de Conexão'),
      ),
      body: Column(
        children: [
          const ConnectionStatusIndicator(),
          Expanded(
            child: ListView(
              padding: const EdgeInsets.all(16),
              children: [
                const SizedBox(height: 16),
                // Card: Escanear QR Code (Recomendado)
                _buildConnectionModeCard(
                  context,
                  icon: Icons.qr_code_scanner,
                  title: 'Escanear QR Code',
                  description: 'Conexão rápida e automática',
                  badge: 'Recomendado',
                  badgeColor: Colors.green,
                  onTap: () async {
                    final result = await Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (_) => const QrCodeScannerScreen(),
                      ),
                    );
                    // Se conectou com sucesso, navegar para grid
                    if (result == true && context.mounted) {
                      Navigator.of(context).popUntil((route) => route.isFirst);
                    }
                  },
                ),
                const SizedBox(height: 16),
                // Card: Descoberta Automática
                _buildConnectionModeCard(
                  context,
                  icon: Icons.wifi,
                  title: 'Descoberta Automática',
                  description: 'Buscar servidores na rede local',
                  onTap: () async {
                    final result = await Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (_) => const DiscoveryScreen(),
                      ),
                    );
                    // Se conectou com sucesso, navegar para grid
                    if (result == true && context.mounted) {
                      Navigator.of(context).popUntil((route) => route.isFirst);
                    }
                  },
                ),
                const SizedBox(height: 16),
                // Card: Conexão Direta
                _buildConnectionModeCard(
                  context,
                  icon: Icons.settings_ethernet,
                  title: 'Conexão Direta',
                  description: 'Informar IP manualmente',
                  onTap: () async {
                    final result = await Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (_) => const DirectConnectionScreen(),
                      ),
                    );
                    // Se conectou com sucesso, navegar para grid
                    if (result == true && context.mounted) {
                      Navigator.of(context).popUntil((route) => route.isFirst);
                    }
                  },
                ),
                const SizedBox(height: 16),
                // Card: Conexão USB Serial
                _buildConnectionModeCard(
                  context,
                  icon: Icons.usb,
                  title: 'Conexão USB Serial',
                  description: 'Conectar via cabo USB',
                  onTap: () {
                    // TODO: Implementar tela de conexão USB
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(
                        content: Text('Conexão USB em desenvolvimento'),
                      ),
                    );
                  },
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildConnectionModeCard(
    BuildContext context, {
    required IconData icon,
    required String title,
    required String description,
    String? badge,
    Color? badgeColor,
    required VoidCallback onTap,
  }) {
    return Card(
      elevation: 2,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Row(
            children: [
              Container(
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: Theme.of(context).colorScheme.primaryContainer,
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Icon(
                  icon,
                  size: 32,
                  color: Theme.of(context).colorScheme.onPrimaryContainer,
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Row(
                      children: [
                        Expanded(
                          child: Text(
                            title,
                            style: Theme.of(context).textTheme.titleMedium?.copyWith(
                                  fontWeight: FontWeight.bold,
                                ),
                          ),
                        ),
                        if (badge != null)
                          Container(
                            padding: const EdgeInsets.symmetric(
                              horizontal: 8,
                              vertical: 4,
                            ),
                            decoration: BoxDecoration(
                              color: badgeColor ?? Colors.blue,
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: Text(
                              badge,
                              style: const TextStyle(
                                color: Colors.white,
                                fontSize: 10,
                                fontWeight: FontWeight.bold,
                              ),
                            ),
                          ),
                      ],
                    ),
                    const SizedBox(height: 4),
                    Text(
                      description,
                      style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                            color: Theme.of(context).colorScheme.onSurfaceVariant,
                          ),
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 8),
              Icon(
                Icons.chevron_right,
                color: Theme.of(context).colorScheme.onSurfaceVariant,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

