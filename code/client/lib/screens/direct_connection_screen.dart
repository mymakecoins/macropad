import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../config/app_config.dart';
import '../models/connection_mode.dart';

class DirectConnectionScreen extends StatefulWidget {
  const DirectConnectionScreen({super.key});

  @override
  State<DirectConnectionScreen> createState() => _DirectConnectionScreenState();
}

class _DirectConnectionScreenState extends State<DirectConnectionScreen> {
  final _ipController = TextEditingController();
  final _portController = TextEditingController(text: AppConfig.defaultServerPort.toString());
  final _pinController = TextEditingController();
  final _formKey = GlobalKey<FormState>();
  bool _isConnecting = false;
  String? _ipError;

  @override
  void initState() {
    super.initState();
    // Definir modo direto ao abrir a tela
    WidgetsBinding.instance.addPostFrameCallback((_) {
      final connectionProvider = context.read<ConnectionProvider>();
      connectionProvider.setConnectionMode(ConnectionMode.direct);
    });
  }

  @override
  void dispose() {
    _ipController.dispose();
    _portController.dispose();
    _pinController.dispose();
    super.dispose();
  }

  bool _isValidIp(String ip) {
    if (ip.isEmpty) return false;
    
    // Validar IPv4
    final ipv4Regex = RegExp(
      r'^((25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)\.){3}(25[0-5]|2[0-4][0-9]|[01]?[0-9][0-9]?)$',
    );
    
    // Validar hostname (ex: servidor.local, localhost)
    final hostnameRegex = RegExp(
      r'^([a-zA-Z0-9]([a-zA-Z0-9\-]{0,61}[a-zA-Z0-9])?\.)*[a-zA-Z0-9]([a-zA-Z0-9\-]{0,61}[a-zA-Z0-9])?$',
    );
    
    return ipv4Regex.hasMatch(ip) || hostnameRegex.hasMatch(ip) || ip == 'localhost';
  }

  String? _validateIp(String? value) {
    if (value == null || value.trim().isEmpty) {
      return 'Por favor, insira um endereço IP';
    }
    
    if (!_isValidIp(value.trim())) {
      return 'Endereço IP inválido';
    }
    
    return null;
  }

  String? _validatePort(String? value) {
    if (value == null || value.trim().isEmpty) {
      return 'Por favor, insira uma porta';
    }
    
    final port = int.tryParse(value.trim());
    if (port == null) {
      return 'Porta inválida';
    }
    
    if (port < 1 || port > 65535) {
      return 'Porta deve estar entre 1 e 65535';
    }
    
    return null;
  }

  Future<void> _connect() async {
    if (!_formKey.currentState!.validate()) {
      return;
    }

    setState(() {
      _isConnecting = true;
      _ipError = null;
    });

    final ip = _ipController.text.trim();
    final portStr = _portController.text.trim();
    final pin = _pinController.text.trim().isEmpty ? null : _pinController.text.trim();

    final port = int.parse(portStr);

    final connectionProvider = context.read<ConnectionProvider>();
    final success = await connectionProvider.connectManually(ip, port: port, pin: pin);

    if (mounted) {
      setState(() {
        _isConnecting = false;
      });

      if (success) {
        // Retornar true para indicar conexão bem-sucedida
        Navigator.of(context).pop(true);
      } else {
        setState(() {
          _ipError = 'Falha ao conectar ao servidor. Verifique o IP e a porta.';
        });
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: const Text('Não foi possível conectar ao servidor'),
            action: SnackBarAction(
              label: 'Tentar novamente',
              onPressed: () => _connect(),
            ),
          ),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Conexão Direta'),
      ),
      body: Form(
        key: _formKey,
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Icon(
                Icons.settings_ethernet,
                size: 64,
                color: Theme.of(context).colorScheme.primary,
              ),
              const SizedBox(height: 16),
              Text(
                'Conexão Direta por IP',
                style: Theme.of(context).textTheme.headlineSmall,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 8),
              Text(
                'Conecte-se diretamente ao servidor informando o endereço IP da máquina onde o servidor está sendo executado.',
                style: Theme.of(context).textTheme.bodyMedium,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 32),
              TextFormField(
                controller: _ipController,
                decoration: InputDecoration(
                  labelText: 'Endereço IP',
                  hintText: '192.168.1.100',
                  prefixIcon: const Icon(Icons.computer),
                  errorText: _ipError,
                  helperText: 'Ex: 192.168.1.100 ou servidor.local',
                ),
                keyboardType: TextInputType.text,
                textInputAction: TextInputAction.next,
                validator: _validateIp,
                enabled: !_isConnecting,
                onChanged: (value) {
                  if (_ipError != null) {
                    setState(() {
                      _ipError = null;
                    });
                  }
                },
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _portController,
                decoration: const InputDecoration(
                  labelText: 'Porta',
                  hintText: '8766',
                  prefixIcon: Icon(Icons.numbers),
                  helperText: 'Porta padrão: 8766',
                ),
                keyboardType: TextInputType.number,
                textInputAction: TextInputAction.next,
                validator: _validatePort,
                enabled: !_isConnecting,
              ),
              const SizedBox(height: 16),
              TextFormField(
                controller: _pinController,
                decoration: const InputDecoration(
                  labelText: 'PIN (opcional)',
                  hintText: 'Código de pareamento',
                  prefixIcon: Icon(Icons.lock),
                  helperText: 'Deixe em branco se não houver PIN',
                ),
                keyboardType: TextInputType.number,
                textInputAction: TextInputAction.done,
                obscureText: true,
                enabled: !_isConnecting,
                onFieldSubmitted: (_) => _connect(),
              ),
              const SizedBox(height: 32),
              if (_isConnecting)
                const Center(
                  child: Column(
                    children: [
                      CircularProgressIndicator(),
                      SizedBox(height: 16),
                      Text('Conectando...'),
                    ],
                  ),
                )
              else
                FilledButton.icon(
                  onPressed: _connect,
                  icon: const Icon(Icons.link),
                  label: const Text('Conectar'),
                  style: FilledButton.styleFrom(
                    padding: const EdgeInsets.symmetric(vertical: 16),
                  ),
                ),
              const SizedBox(height: 16),
              OutlinedButton.icon(
                onPressed: _isConnecting
                    ? null
                    : () {
                        _ipController.clear();
                        _portController.text = AppConfig.defaultServerPort.toString();
                        _pinController.clear();
                        _formKey.currentState?.reset();
                        setState(() {
                          _ipError = null;
                        });
                      },
                icon: const Icon(Icons.clear),
                label: const Text('Limpar'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}


