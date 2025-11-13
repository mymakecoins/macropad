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
        String? modeText;

        switch (status) {
          case ConnectionStatus.connected:
            statusColor = Colors.green;
            statusIcon = Icons.check_circle;
            modeText = mode.displayName;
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
            modeText = mode.displayName;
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
          decoration: BoxDecoration(
            color: statusColor.withAlpha((0.1 * 255).round()),
            border: Border(
              bottom: BorderSide(
                color: statusColor.withAlpha((0.3 * 255).round()),
                width: 1,
              ),
            ),
          ),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(
                statusIcon,
                size: 18,
                color: statusColor,
              ),
              const SizedBox(width: 8),
              Flexible(
                child: Text(
                  statusText,
                  style: TextStyle(
                    color: statusColor,
                    fontWeight: FontWeight.w500,
                    fontSize: 13,
                  ),
                  overflow: TextOverflow.ellipsis,
                ),
              ),
              if (modeText != null && status == ConnectionStatus.connected) ...[
                const SizedBox(width: 8),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                  decoration: BoxDecoration(
                    color: statusColor.withAlpha((0.2 * 255).round()),
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Text(
                    modeText,
                    style: TextStyle(
                      color: statusColor,
                      fontSize: 10,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                ),
              ],
            ],
          ),
        );
      },
    );
  }
}

