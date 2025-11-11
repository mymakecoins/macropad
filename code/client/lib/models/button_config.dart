import 'action.dart';

class ButtonConfig {
  final String id;
  final String label;
  final String? iconPath;
  final String? iconName;
  final List<Action> actions;
  final String? targetPageId; // Para navegação entre páginas

  ButtonConfig({
    required this.id,
    required this.label,
    this.iconPath,
    this.iconName,
    this.actions = const [],
    this.targetPageId,
  });

  factory ButtonConfig.fromJson(Map<String, dynamic> json) {
    return ButtonConfig(
      id: json['id'] as String,
      label: json['label'] as String,
      iconPath: json['iconPath'] as String?,
      iconName: json['iconName'] as String?,
      actions: (json['actions'] as List<dynamic>?)
              ?.map((e) => Action.fromJson(e as Map<String, dynamic>))
              .toList() ??
          [],
      targetPageId: json['targetPageId'] as String?,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'label': label,
      'iconPath': iconPath,
      'iconName': iconName,
      'actions': actions.map((e) => e.toJson()).toList(),
      'targetPageId': targetPageId,
    };
  }

  ButtonConfig copyWith({
    String? id,
    String? label,
    String? iconPath,
    String? iconName,
    List<Action>? actions,
    String? targetPageId,
  }) {
    return ButtonConfig(
      id: id ?? this.id,
      label: label ?? this.label,
      iconPath: iconPath ?? this.iconPath,
      iconName: iconName ?? this.iconName,
      actions: actions ?? this.actions,
      targetPageId: targetPageId ?? this.targetPageId,
    );
  }
}

