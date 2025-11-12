import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../models/connection_status.dart';
import '../models/connection_mode.dart';

class ConnectionStatusIndicator extends StatelessWidget {
  const ConnectionStatusIndicator({super.key});

  @override
  Widget build(BuildContext context) {
    return Consumer<ConnectionProvider>(
      builder: (context, connectionProvider, _) {
        final status = connectionProvider.status;
        final server = connectionProvider.connectedServer;
        final mode = connectionProvider.connectionMode;

        Color statusColor;
        IconData statusIcon;
        String statusText;

        switch (status) {
          case ConnectionStatus.connected:
            statusColor = Colors.green;
            statusIcon = Icons.check_circle;
            if (server != null) {
              if (mode == ConnectionMode.direct && server.ipAddress.isNotEmpty) {
                statusText = 'Conectado via IP: ${server.ipAddress}:${server.port}';
              } else {
                statusText = 'Conectado a ${server.name}';
              }
            } else {
              statusText = 'Conectado ao PC';
            }
            break;
          case ConnectionStatus.connecting:
          case ConnectionStatus.discovering:
            statusColor = Colors.orange;
            statusIcon = Icons.sync;
            statusText = status.displayName;
            break;
          case ConnectionStatus.error:
            statusColor = Colors.red;
            statusIcon = Icons.error;
            statusText = 'Erro de conexão';
            break;
          default:
            statusColor = Colors.grey;
            statusIcon = Icons.wifi_off;
            statusText = 'Desconectado';
        }

        return Container(
          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
          color: statusColor.withAlpha((0.1 * 255).round()),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(
                statusIcon,
                size: 16,
                color: statusColor,
              ),
              const SizedBox(width: 8),
              Text(
                statusText,
                style: TextStyle(
                  color: statusColor,
                  fontWeight: FontWeight.w500,
                ),
              ),
            ],
          ),
        );
      },
    );
  }
}

