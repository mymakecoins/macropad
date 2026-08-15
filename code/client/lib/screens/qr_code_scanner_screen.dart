import 'package:flutter/material.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import 'package:provider/provider.dart';
import '../providers/connection_provider.dart';
import '../models/qr_code_pairing_data.dart';
import '../services/qr_code_parser_service.dart';
import '../models/connection_status.dart';

class QrCodeScannerScreen extends StatefulWidget {
  const QrCodeScannerScreen({super.key});

  @override
  State<QrCodeScannerScreen> createState() => _QrCodeScannerScreenState();
}

class _QrCodeScannerScreenState extends State<QrCodeScannerScreen> {
  final MobileScannerController _controller = MobileScannerController();
  final QrCodeParserService _parserService = QrCodeParserService();
  bool _isProcessing = false;
  bool _hasScanned = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _handleBarcode(BarcodeCapture capture) async {
    if (_isProcessing || _hasScanned) return;

    if (capture.barcodes.isEmpty) return;
    final barcode = capture.barcodes.first;
    if (barcode.rawValue == null) return;

    final rawValue = barcode.rawValue!;
    
    setState(() {
      _isProcessing = true;
      _hasScanned = true;
    });

    // Pausar scanner temporariamente
    await _controller.stop();

    // Parse do QR Code
    final qrData = _parserService.parseQrCodeData(rawValue);

    if (qrData == null) {
      final errorMessage = _parserService.getErrorMessage(rawValue);
      
      if (mounted) {
        setState(() {
          _isProcessing = false;
          _hasScanned = false;
        });

        await _controller.start();

        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(errorMessage ?? 'QR Code inválido'),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 3),
          ),
        );
      }
      return;
    }

    // Validar se não expirou
    if (qrData.pairing.isExpired()) {
      if (mounted) {
        setState(() {
          _isProcessing = false;
          _hasScanned = false;
        });

        await _controller.start();

        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('QR Code expirado. Por favor, gere um novo QR Code no servidor.'),
            backgroundColor: Colors.orange,
            duration: Duration(seconds: 4),
          ),
        );
      }
      return;
    }

    // Conectar usando dados do QR Code
    if (mounted) {
      await _connectFromQrCode(qrData);
    }
  }

  Future<void> _connectFromQrCode(QrCodePairingData qrData) async {
    final connectionProvider = context.read<ConnectionProvider>();
    
    // Mostrar diálogo de confirmação
    final shouldConnect = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Conectar ao Servidor'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Servidor: ${qrData.server.name}'),
            const SizedBox(height: 8),
            Text('Endereço: ${qrData.server.formattedAddress}'),
            const SizedBox(height: 8),
            Text('PIN: ${qrData.pairing.pin}'),
          ],
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: const Text('Cancelar'),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: const Text('Conectar'),
          ),
        ],
      ),
    );

    if (shouldConnect != true) {
      setState(() {
        _isProcessing = false;
        _hasScanned = false;
      });
      await _controller.start();
      return;
    }

    // Conectar ao servidor
    final serverAddress = qrData.server.formattedAddress;
    final pin = qrData.pairing.pin;

    setState(() {
      _isProcessing = true;
    });

    final success = await connectionProvider.connectManually(
      '${qrData.server.ip}:${qrData.server.port}',
      pin: pin,
    );

    if (mounted) {
      if (success) {
        // Navegar para a tela principal se conectado com sucesso
        Navigator.of(context).popUntil((route) => route.isFirst);
      } else {
        setState(() {
          _isProcessing = false;
          _hasScanned = false;
        });

        await _controller.start();

        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Falha ao conectar ao servidor'),
            backgroundColor: Colors.red,
            duration: Duration(seconds: 3),
          ),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Escanear QR Code'),
      ),
      body: Stack(
        children: [
          // Scanner de QR Code
          MobileScanner(
            controller: _controller,
            onDetect: _handleBarcode,
          ),

          // Overlay com guia de escaneamento
          if (!_isProcessing)
            Positioned.fill(
              child: CustomPaint(
                painter: QrScannerOverlay(),
                child: Container(),
              ),
            ),

          // Instruções
          if (!_isProcessing && !_hasScanned)
            Positioned(
              bottom: 32,
              left: 16,
              right: 16,
              child: Card(
                elevation: 4,
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Icon(
                        Icons.qr_code_scanner,
                        size: 48,
                        color: Theme.of(context).colorScheme.primary,
                      ),
                      const SizedBox(height: 16),
                      Text(
                        'Posicione o QR Code dentro da área',
                        style: Theme.of(context).textTheme.titleMedium,
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 8),
                      Text(
                        'O QR Code será escaneado automaticamente',
                        style: Theme.of(context).textTheme.bodyMedium,
                        textAlign: TextAlign.center,
                      ),
                    ],
                  ),
                ),
              ),
            ),
          
          // Estado de QR Code detectado
          if (_hasScanned && !_isProcessing)
            Positioned(
              bottom: 32,
              left: 16,
              right: 16,
              child: Card(
                elevation: 4,
                color: Theme.of(context).colorScheme.primaryContainer,
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Row(
                    children: [
                      Icon(
                        Icons.check_circle,
                        color: Theme.of(context).colorScheme.onPrimaryContainer,
                      ),
                      const SizedBox(width: 16),
                      Expanded(
                        child: Text(
                          'QR Code detectado! Processando...',
                          style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                                color: Theme.of(context).colorScheme.onPrimaryContainer,
                              ),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ),

          // Loading durante processamento
          if (_isProcessing)
            Container(
              color: Colors.black54,
              child: Center(
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    const CircularProgressIndicator(
                      valueColor: AlwaysStoppedAnimation<Color>(Colors.white),
                    ),
                    const SizedBox(height: 16),
                    Text(
                      _hasScanned ? 'Conectando ao servidor...' : 'Processando QR Code...',
                      style: const TextStyle(
                        color: Colors.white,
                        fontSize: 16,
                      ),
                    ),
                  ],
                ),
              ),
            ),
        ],
      ),
    );
  }
}

/// Overlay visual para guiar o usuário na área de escaneamento
class QrScannerOverlay extends CustomPainter {
  @override
  void paint(Canvas canvas, Size size) {
    final paint = Paint()
      ..color = Colors.black54
      ..style = PaintingStyle.fill;

    final scanAreaSize = size.width * 0.7;
    final scanAreaLeft = (size.width - scanAreaSize) / 2;
    final scanAreaTop = (size.height - scanAreaSize) / 2 - 50;

    // Desenhar overlay escuro ao redor
    final path = Path()
      ..addRect(Rect.fromLTWH(0, 0, size.width, size.height))
      ..addRRect(
        RRect.fromRectAndRadius(
          Rect.fromLTWH(scanAreaLeft, scanAreaTop, scanAreaSize, scanAreaSize),
          const Radius.circular(16),
        ),
      )
      ..fillType = PathFillType.evenOdd;

    canvas.drawPath(path, paint);

    // Desenhar borda da área de escaneamento
    final borderPaint = Paint()
      ..color = Colors.white
      ..style = PaintingStyle.stroke
      ..strokeWidth = 3;

    final cornerLength = 30.0;
    final cornerRadius = 16.0;

    // Canto superior esquerdo
    canvas.drawLine(
      Offset(scanAreaLeft + cornerRadius, scanAreaTop),
      Offset(scanAreaLeft + cornerLength, scanAreaTop),
      borderPaint,
    );
    canvas.drawLine(
      Offset(scanAreaLeft, scanAreaTop + cornerRadius),
      Offset(scanAreaLeft, scanAreaTop + cornerLength),
      borderPaint,
    );

    // Canto superior direito
    canvas.drawLine(
      Offset(scanAreaLeft + scanAreaSize - cornerLength, scanAreaTop),
      Offset(scanAreaLeft + scanAreaSize - cornerRadius, scanAreaTop),
      borderPaint,
    );
    canvas.drawLine(
      Offset(scanAreaLeft + scanAreaSize, scanAreaTop + cornerRadius),
      Offset(scanAreaLeft + scanAreaSize, scanAreaTop + cornerLength),
      borderPaint,
    );

    // Canto inferior esquerdo
    canvas.drawLine(
      Offset(scanAreaLeft, scanAreaTop + scanAreaSize - cornerLength),
      Offset(scanAreaLeft, scanAreaTop + scanAreaSize - cornerRadius),
      borderPaint,
    );
    canvas.drawLine(
      Offset(scanAreaLeft + cornerRadius, scanAreaTop + scanAreaSize),
      Offset(scanAreaLeft + cornerLength, scanAreaTop + scanAreaSize),
      borderPaint,
    );

    // Canto inferior direito
    canvas.drawLine(
      Offset(scanAreaLeft + scanAreaSize - cornerLength, scanAreaTop + scanAreaSize),
      Offset(scanAreaLeft + scanAreaSize - cornerRadius, scanAreaTop + scanAreaSize),
      borderPaint,
    );
    canvas.drawLine(
      Offset(scanAreaLeft + scanAreaSize, scanAreaTop + scanAreaSize - cornerLength),
      Offset(scanAreaLeft + scanAreaSize, scanAreaTop + scanAreaSize - cornerRadius),
      borderPaint,
    );
  }

  @override
  bool shouldRepaint(covariant CustomPainter oldDelegate) => false;
}

