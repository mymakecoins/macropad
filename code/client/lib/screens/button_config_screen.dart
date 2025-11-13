import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../models/button_config.dart';
import '../models/action.dart' as models;
import '../models/action_type.dart';
import '../providers/profile_provider.dart';
import '../widgets/macro_button.dart';

class ButtonConfigScreen extends StatefulWidget {
  final ButtonConfig? buttonConfig;
  final int row;
  final int column;
  final String pageId;

  const ButtonConfigScreen({
    super.key,
    this.buttonConfig,
    required this.row,
    required this.column,
    required this.pageId,
  });

  @override
  State<ButtonConfigScreen> createState() => _ButtonConfigScreenState();
}

class _ButtonConfigScreenState extends State<ButtonConfigScreen> {
  late TextEditingController _labelController;
  late String? _selectedIconName;
  late Color _selectedColor;
  late List<models.Action> _actions;

  @override
  void initState() {
    super.initState();
    _labelController = TextEditingController(
      text: widget.buttonConfig?.label ?? '',
    );
    _selectedIconName = widget.buttonConfig?.iconName;
    _selectedColor = Colors.blue; // TODO: Implementar cor do botão
    _actions = List.from(widget.buttonConfig?.actions ?? []);
  }

  @override
  void dispose() {
    _labelController.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Configurar Botão'),
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Preview do botão
            Card(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  children: [
                    Text(
                      'Preview',
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                    const SizedBox(height: 16),
                    SizedBox(
                      width: 120,
                      height: 120,
                      child: MacroButton(
                        buttonConfig: ButtonConfig(
                          id: widget.buttonConfig?.id ?? 'preview',
                          label: _labelController.text.isEmpty
                              ? 'Nome do Botão'
                              : _labelController.text,
                          iconName: _selectedIconName,
                          actions: _actions,
                        ),
                        onTap: () {},
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 24),
            // Campo Nome do Botão
            TextField(
              controller: _labelController,
              decoration: const InputDecoration(
                labelText: 'Nome do Botão',
                border: OutlineInputBorder(),
              ),
              onChanged: (_) => setState(() {}),
            ),
            const SizedBox(height: 16),
            // Seletor de Ícone
            Card(
              child: ListTile(
                title: const Text('Ícone'),
                trailing: Icon(_getIconData(_selectedIconName)),
                onTap: () => _showIconPicker(context),
              ),
            ),
            const SizedBox(height: 16),
            // Seletor de Cor
            Card(
              child: ListTile(
                title: const Text('Cor de Fundo'),
                trailing: Container(
                  width: 32,
                  height: 32,
                  decoration: BoxDecoration(
                    color: _selectedColor,
                    shape: BoxShape.circle,
                    border: Border.all(color: Colors.grey),
                  ),
                ),
                onTap: () => _showColorPicker(context),
              ),
            ),
            const SizedBox(height: 24),
            // Lista de Ações
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Text(
                  'Ações/Macros',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                FilledButton.icon(
                  onPressed: () => _showAddActionDialog(context),
                  icon: const Icon(Icons.add),
                  label: const Text('Adicionar'),
                ),
              ],
            ),
            const SizedBox(height: 8),
            if (_actions.isEmpty)
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Text(
                    'Nenhuma ação configurada',
                    style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                          color: Theme.of(context).colorScheme.onSurfaceVariant,
                        ),
                    textAlign: TextAlign.center,
                  ),
                ),
              )
            else
              ReorderableListView.builder(
                shrinkWrap: true,
                physics: const NeverScrollableScrollPhysics(),
                itemCount: _actions.length,
                onReorder: (oldIndex, newIndex) {
                  setState(() {
                    if (newIndex > oldIndex) {
                      newIndex -= 1;
                    }
                    final item = _actions.removeAt(oldIndex);
                    _actions.insert(newIndex, item);
                  });
                },
                itemBuilder: (context, index) {
                  final action = _actions[index];
                  return Card(
                    key: ValueKey(action.id),
                    margin: const EdgeInsets.only(bottom: 8),
                    child: ListTile(
                      leading: Icon(action.type.icon),
                      title: Text(action.type.displayName),
                      subtitle: Text(_getActionDescription(action)),
                      trailing: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          IconButton(
                            icon: const Icon(Icons.edit),
                            onPressed: () => _editAction(context, index),
                          ),
                          IconButton(
                            icon: const Icon(Icons.delete),
                            onPressed: () {
                              setState(() {
                                _actions.removeAt(index);
                              });
                            },
                          ),
                        ],
                      ),
                    ),
                  );
                },
              ),
            const SizedBox(height: 24),
            // Botões de ação
            Row(
              children: [
                Expanded(
                  child: OutlinedButton(
                    onPressed: () => Navigator.of(context).pop(),
                    child: const Text('Cancelar'),
                  ),
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: FilledButton(
                    onPressed: _saveButton,
                    child: const Text('Salvar'),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  IconData _getIconData(String? iconName) {
    // Mapear nomes de ícones para IconData
    // Por enquanto, retornar ícones padrão
    if (iconName == null) return Icons.circle;
    
    switch (iconName.toLowerCase()) {
      case 'keyboard':
        return Icons.keyboard;
      case 'mouse':
        return Icons.mouse;
      case 'folder':
        return Icons.folder;
      case 'settings':
        return Icons.settings;
      default:
        return Icons.circle;
    }
  }

  String _getActionDescription(models.Action action) {
    switch (action.type) {
      case ActionType.keyboardShortcut:
        final keys = action.parameters['keys'] as List<dynamic>?;
        return keys?.join(' + ') ?? '';
      case ActionType.text:
        return action.parameters['text'] as String? ?? '';
      case ActionType.delay:
        final ms = action.parameters['milliseconds'] as int? ?? 0;
        return '${ms}ms';
      case ActionType.systemCommand:
        return action.parameters['command'] as String? ?? '';
      case ActionType.navigateToPage:
        return action.parameters['pageId'] as String? ?? '';
      default:
        return '';
    }
  }

  void _showIconPicker(BuildContext context) {
    final icons = [
      {'name': 'circle', 'icon': Icons.circle},
      {'name': 'keyboard', 'icon': Icons.keyboard},
      {'name': 'mouse', 'icon': Icons.mouse},
      {'name': 'folder', 'icon': Icons.folder},
      {'name': 'settings', 'icon': Icons.settings},
      {'name': 'play', 'icon': Icons.play_arrow},
      {'name': 'stop', 'icon': Icons.stop},
      {'name': 'pause', 'icon': Icons.pause},
    ];

    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Selecionar Ícone'),
        content: SizedBox(
          width: double.maxFinite,
          child: GridView.builder(
            shrinkWrap: true,
            gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 4,
            ),
            itemCount: icons.length,
            itemBuilder: (context, index) {
              final iconData = icons[index];
              return InkWell(
                onTap: () {
                  setState(() {
                    _selectedIconName = iconData['name'] as String;
                  });
                  Navigator.of(context).pop();
                },
                child: Icon(iconData['icon'] as IconData),
              );
            },
          ),
        ),
      ),
    );
  }

  void _showColorPicker(BuildContext context) {
    final colors = [
      Colors.blue,
      Colors.red,
      Colors.green,
      Colors.orange,
      Colors.purple,
      Colors.teal,
      Colors.pink,
      Colors.amber,
    ];

    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Selecionar Cor'),
        content: SizedBox(
          width: double.maxFinite,
          child: GridView.builder(
            shrinkWrap: true,
            gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 4,
            ),
            itemCount: colors.length,
            itemBuilder: (context, index) {
              final color = colors[index];
              return InkWell(
                onTap: () {
                  setState(() {
                    _selectedColor = color;
                  });
                  Navigator.of(context).pop();
                },
                child: Container(
                  margin: const EdgeInsets.all(8),
                  decoration: BoxDecoration(
                    color: color,
                    shape: BoxShape.circle,
                    border: Border.all(color: Colors.grey),
                  ),
                ),
              );
            },
          ),
        ),
      ),
    );
  }

  void _showAddActionDialog(BuildContext context) {
    showDialog(
      context: context,
      builder: (context) => _AddActionDialog(
        onActionAdded: (action) {
          setState(() {
            _actions.add(action);
          });
        },
      ),
    );
  }

  void _editAction(BuildContext context, int index) {
    showDialog(
      context: context,
      builder: (context) => _AddActionDialog(
        action: _actions[index],
        onActionAdded: (action) {
          setState(() {
            _actions[index] = action;
          });
        },
      ),
    );
  }

  void _saveButton() {
    final profileProvider = context.read<ProfileProvider>();
    final profile = profileProvider.currentProfile;
    if (profile == null) return;

    final page = profile.pages.firstWhere(
      (p) => p.id == widget.pageId,
      orElse: () => profile.pages.first,
    );

    final buttonIndex = widget.row * page.columns + widget.column;
    final buttonId = widget.buttonConfig?.id ?? 
        'btn_${widget.pageId}_${widget.row}_${widget.column}';

    final updatedButton = ButtonConfig(
      id: buttonId,
      label: _labelController.text.isEmpty ? 'Botão' : _labelController.text,
      iconName: _selectedIconName,
      actions: _actions,
    );

    final updatedButtons = List<ButtonConfig>.from(page.buttons);
    if (buttonIndex < updatedButtons.length) {
      updatedButtons[buttonIndex] = updatedButton;
    } else {
      // Adicionar novos botões até o índice necessário
      while (updatedButtons.length <= buttonIndex) {
        updatedButtons.add(ButtonConfig(
          id: 'btn_${updatedButtons.length}',
          label: 'Botão ${updatedButtons.length + 1}',
        ));
      }
      updatedButtons[buttonIndex] = updatedButton;
    }

    final updatedPage = page.copyWith(buttons: updatedButtons);
    profileProvider.updatePageInCurrentProfile(updatedPage);

    Navigator.of(context).pop(true);
  }
}

class _AddActionDialog extends StatefulWidget {
  final models.Action? action;
  final Function(models.Action) onActionAdded;

  const _AddActionDialog({
    this.action,
    required this.onActionAdded,
  });

  @override
  State<_AddActionDialog> createState() => _AddActionDialogState();
}

class _AddActionDialogState extends State<_AddActionDialog> {
  ActionType? _selectedType;
  final Map<String, dynamic> _parameters = {};

  @override
  void initState() {
    super.initState();
    if (widget.action != null) {
      _selectedType = widget.action!.type;
      _parameters.addAll(widget.action!.parameters);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Text(widget.action == null ? 'Adicionar Ação' : 'Editar Ação'),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            DropdownButtonFormField<ActionType>(
              value: _selectedType,
              decoration: const InputDecoration(
                labelText: 'Tipo de Ação',
                border: OutlineInputBorder(),
              ),
              items: ActionType.values.map((type) {
                return DropdownMenuItem(
                  value: type,
                  child: Row(
                    children: [
                      Icon(type.icon, size: 20),
                      const SizedBox(width: 8),
                      Text(type.displayName),
                    ],
                  ),
                );
              }).toList(),
              onChanged: (value) {
                setState(() {
                  _selectedType = value;
                  _parameters.clear();
                });
              },
            ),
            if (_selectedType != null) ...[
              const SizedBox(height: 16),
              _buildActionParameters(),
            ],
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(),
          child: const Text('Cancelar'),
        ),
        FilledButton(
          onPressed: _selectedType == null ? null : _saveAction,
          child: const Text('Salvar'),
        ),
      ],
    );
  }

  Widget _buildActionParameters() {
    if (_selectedType == null) return const SizedBox.shrink();

    switch (_selectedType!) {
      case ActionType.keyboardShortcut:
        return TextField(
          decoration: const InputDecoration(
            labelText: 'Teclas (ex: Ctrl+C)',
            border: OutlineInputBorder(),
            hintText: 'Ctrl, Alt, Shift, etc.',
          ),
          onChanged: (value) {
            _parameters['keys'] = value.split('+').map((e) => e.trim()).toList();
          },
        );
      case ActionType.text:
        return TextField(
          decoration: const InputDecoration(
            labelText: 'Texto',
            border: OutlineInputBorder(),
          ),
          onChanged: (value) {
            _parameters['text'] = value;
          },
        );
      case ActionType.delay:
        return TextField(
          decoration: const InputDecoration(
            labelText: 'Milissegundos',
            border: OutlineInputBorder(),
          ),
          keyboardType: TextInputType.number,
          onChanged: (value) {
            _parameters['milliseconds'] = int.tryParse(value) ?? 0;
          },
        );
      case ActionType.systemCommand:
        return TextField(
          decoration: const InputDecoration(
            labelText: 'Comando',
            border: OutlineInputBorder(),
          ),
          onChanged: (value) {
            _parameters['command'] = value;
          },
        );
      case ActionType.navigateToPage:
        return TextField(
          decoration: const InputDecoration(
            labelText: 'ID da Página',
            border: OutlineInputBorder(),
          ),
          onChanged: (value) {
            _parameters['pageId'] = value;
          },
        );
    }
  }

  void _saveAction() {
    if (_selectedType == null) return;

    final action = models.Action(
      id: widget.action?.id ?? DateTime.now().millisecondsSinceEpoch.toString(),
      type: _selectedType!,
      parameters: Map<String, dynamic>.from(_parameters),
    );

    widget.onActionAdded(action);
    Navigator.of(context).pop();
  }
}

