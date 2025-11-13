import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../models/connection_status.dart';
import 'connection_mode_screen.dart';
import 'grid_screen.dart';

class HomeScreen extends StatelessWidget {
  const HomeScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Consumer<ConnectionProvider>(
      builder: (context, connectionProvider, _) {
        final status = connectionProvider.status;

        if (status == ConnectionStatus.disconnected || 
            status == ConnectionStatus.error) {
          return const ConnectionModeScreen();
        }

        return const GridScreen();
      },
    );
  }
}

