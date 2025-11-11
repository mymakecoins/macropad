import 'package:flutter/material.dart';
import '../models/button_config.dart';

class MacroButton extends StatelessWidget {
  final ButtonConfig? buttonConfig;
  final VoidCallback onTap;

  const MacroButton({
    super.key,
    this.buttonConfig,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final isEmpty = buttonConfig == null;

    return Card(
      elevation: 2,
      child: InkWell(
        onTap: isEmpty ? null : onTap,
        borderRadius: BorderRadius.circular(12),
        child: Container(
          padding: const EdgeInsets.all(8),
          child: isEmpty
              ? const Icon(
                  Icons.add,
                  size: 32,
                  color: Colors.grey,
                )
              : Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    if (buttonConfig!.iconName != null ||
                        buttonConfig!.iconPath != null)
                      Icon(
                        _getIcon(buttonConfig!.iconName),
                        size: 32,
                        color: Theme.of(context).colorScheme.primary,
                      )
                    else
                      Icon(
                        Icons.circle,
                        size: 32,
                        color: Theme.of(context).colorScheme.primary,
                      ),
                    const SizedBox(height: 8),
                    Text(
                      buttonConfig!.label,
                      textAlign: TextAlign.center,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ],
                ),
        ),
      ),
    );
  }

  IconData _getIcon(String? iconName) {
    // Mapear nomes de ícones para IconData
    // Por enquanto, retornar um ícone padrão
    return Icons.circle;
  }
}

