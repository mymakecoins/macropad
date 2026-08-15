import 'button_config.dart';

class PageConfig {
  final String id;
  final String name;
  final int rows;
  final int columns;
  final List<ButtonConfig> buttons;

  PageConfig({
    required this.id,
    required this.name,
    required this.rows,
    required this.columns,
    this.buttons = const [],
  });

  factory PageConfig.fromJson(Map<String, dynamic> json) {
    return PageConfig(
      id: json['id'] as String,
      name: json['name'] as String,
      rows: json['rows'] as int,
      columns: json['columns'] as int,
      buttons: (json['buttons'] as List<dynamic>?)
              ?.map((e) => ButtonConfig.fromJson(e as Map<String, dynamic>))
              .toList() ??
          [],
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'name': name,
      'rows': rows,
      'columns': columns,
      'buttons': buttons.map((e) => e.toJson()).toList(),
    };
  }

  PageConfig copyWith({
    String? id,
    String? name,
    int? rows,
    int? columns,
    List<ButtonConfig>? buttons,
  }) {
    return PageConfig(
      id: id ?? this.id,
      name: name ?? this.name,
      rows: rows ?? this.rows,
      columns: columns ?? this.columns,
      buttons: buttons ?? this.buttons,
    );
  }

  ButtonConfig? getButtonAt(int row, int column) {
    final index = row * columns + column;
    if (index >= 0 && index < buttons.length) {
      return buttons[index];
    }
    return null;
  }
}

