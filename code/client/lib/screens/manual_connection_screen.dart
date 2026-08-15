import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../config/app_config.dart';

class ManualConnectionScreen extends StatefulWidget {
  const ManualConnectionScreen({super.key});

  @override
  State<ManualConnectionScreen> createState() => _ManualConnectionScreenState();
}

class _ManualConnectionScreenState extends State<ManualConnectionScreen> {
  final _ipController = TextEditingController(text: AppConfig.defaultServerHost);
  final _portController = TextEditingController(text: AppConfig.defaultServerPort.toString());
  final _pinController = TextEditingController();

  @override
  void dispose() {
    _ipController.dispose();
    _portController.dispose();
    _pinController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Conexão Manual'),
      ),
      body: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(
              'Conectar manualmente',
              style: Theme.of(context).textTheme.headlineSmall,
            ),
            const SizedBox(height: 8),
            Text(
              'Insira o endereço IP e a porta do servidor',
              style: Theme.of(context).textTheme.bodyMedium,
            ),
            const SizedBox(height: 24),
            TextField(
              controller: _ipController,
              decoration: const InputDecoration(
                labelText: 'Endereço IP',
                hintText: 'localhost',
                prefixIcon: Icon(Icons.computer),
              ),
              keyboardType: TextInputType.text,
            ),
            const SizedBox(height: 16),
            TextField(
              controller: _portController,
              decoration: const InputDecoration(
                labelText: 'Porta',
                hintText: '8766',
                prefixIcon: Icon(Icons.numbers),
              ),
              keyboardType: TextInputType.number,
            ),
            const SizedBox(height: 16),
            TextField(
              controller: _pinController,
              decoration: const InputDecoration(
                labelText: 'PIN (opcional)',
                hintText: 'Código de pareamento',
                prefixIcon: Icon(Icons.lock),
              ),
              keyboardType: TextInputType.number,
              obscureText: true,
            ),
            const SizedBox(height: 24),
            FilledButton(
              onPressed: _connect,
              child: const Text('Conectar'),
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _connect() async {
    final ip = _ipController.text.trim();
    final portStr = _portController.text.trim();
    final pin = _pinController.text.trim().isEmpty ? null : _pinController.text.trim();

    if (ip.isEmpty || portStr.isEmpty) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Por favor, preencha o IP e a porta'),
          ),
        );
      }
      return;
    }

    final port = int.tryParse(portStr);
    if (port == null) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Porta inválida'),
          ),
        );
      }
      return;
    }

    final connectionProvider = context.read<ConnectionProvider>();
    final success = await connectionProvider.connectManually(ip, port: port, pin: pin);

    if (mounted) {
      if (success) {
        Navigator.of(context).pop();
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

