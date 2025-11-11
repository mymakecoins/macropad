import 'action_type.dart';

class Action {
  final String id;
  final ActionType type;
  final Map<String, dynamic> parameters;

  Action({
    required this.id,
    required this.type,
    required this.parameters,
  });

  factory Action.fromJson(Map<String, dynamic> json) {
    return Action(
      id: json['id'] as String,
      type: ActionType.values.firstWhere(
        (e) => e.toString() == 'ActionType.${json['type']}',
        orElse: () => ActionType.keyboardShortcut,
      ),
      parameters: json['parameters'] as Map<String, dynamic>,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'type': type.toString().split('.').last,
      'parameters': parameters,
    };
  }

  // Factory methods para criar ações específicas
  factory Action.keyboardShortcut({
    required String id,
    required List<String> keys,
  }) {
    return Action(
      id: id,
      type: ActionType.keyboardShortcut,
      parameters: {'keys': keys},
    );
  }

  factory Action.text({
    required String id,
    required String text,
  }) {
    return Action(
      id: id,
      type: ActionType.text,
      parameters: {'text': text},
    );
  }

  factory Action.systemCommand({
    required String id,
    required String command,
  }) {
    return Action(
      id: id,
      type: ActionType.systemCommand,
      parameters: {'command': command},
    );
  }

  factory Action.delay({
    required String id,
    required int milliseconds,
  }) {
    return Action(
      id: id,
      type: ActionType.delay,
      parameters: {'milliseconds': milliseconds},
    );
  }

  factory Action.navigateToPage({
    required String id,
    required String pageId,
  }) {
    return Action(
      id: id,
      type: ActionType.navigateToPage,
      parameters: {'pageId': pageId},
    );
  }
}

