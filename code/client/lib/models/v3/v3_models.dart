class V3Action {
  final String type;
  final String? value;

  const V3Action({
    required this.type,
    this.value,
  });

  factory V3Action.fromJson(Map<String, dynamic> json) {
    return V3Action(
      type: json['type'] as String? ?? 'unknown',
      value: json['value'] as String?,
    );
  }

  Map<String, dynamic> toJson() => {
        'type': type,
        if (value != null) 'value': value,
      };
}

class V3Button {
  final List<V3Action> actions;

  const V3Button({
    required this.actions,
  });

  factory V3Button.fromJson(Map<String, dynamic> json) {
    final actionsList = (json['actions'] as List<dynamic>?)
            ?.map((e) => V3Action.fromJson(e as Map<String, dynamic>))
            .toList() ??
        [];
    return V3Button(actions: actionsList);
  }

  Map<String, dynamic> toJson() => {
        'actions': actions.map((a) => a.toJson()).toList(),
      };
}

class V3Page {
  final List<V3Button> buttons;

  const V3Page({
    required this.buttons,
  });

  factory V3Page.fromJson(Map<String, dynamic> json) {
    final buttonsList = (json['buttons'] as List<dynamic>?)
            ?.map((e) => V3Button.fromJson(e as Map<String, dynamic>))
            .toList() ??
        [];
    return V3Page(buttons: buttonsList);
  }

  Map<String, dynamic> toJson() => {
        'buttons': buttons.map((b) => b.toJson()).toList(),
      };
}

class V3Configuration {
  final String id;
  final int version;
  final List<V3Page> pages;

  const V3Configuration({
    required this.id,
    required this.version,
    required this.pages,
  });

  factory V3Configuration.fromJson(Map<String, dynamic> json) {
    final pagesList = (json['pages'] as List<dynamic>?)
            ?.map((e) => V3Page.fromJson(e as Map<String, dynamic>))
            .toList() ??
        [];
    return V3Configuration(
      id: json['id'] as String? ?? '',
      version: json['version'] as int? ?? 1,
      pages: pagesList,
    );
  }

  Map<String, dynamic> toJson() => {
        'id': id,
        'version': version,
        'pages': pages.map((p) => p.toJson()).toList(),
      };
}

class V3PairingData {
  final String sessionId;
  final String rawSecret;
  final String certificateFingerprint;

  const V3PairingData({
    required this.sessionId,
    required this.rawSecret,
    required this.certificateFingerprint,
  });

  factory V3PairingData.parse(String rawContent) {
    final trimmed = rawContent.trim();
    if (trimmed.startsWith('macropad://pairing')) {
      final uri = Uri.parse(trimmed);
      return V3PairingData(
        sessionId: uri.queryParameters['sessionId'] ?? '',
        rawSecret: uri.queryParameters['rawSecret'] ?? '',
        certificateFingerprint: uri.queryParameters['cert'] ?? uri.queryParameters['certificateFingerprint'] ?? '',
      );
    }

    return const V3PairingData(sessionId: '', rawSecret: '', certificateFingerprint: '');
  }
}

class V3ClaimResult {
  final String deviceId;
  final String token;
  final String name;

  const V3ClaimResult({
    required this.deviceId,
    required this.token,
    required this.name,
  });

  factory V3ClaimResult.fromJson(Map<String, dynamic> json) {
    return V3ClaimResult(
      deviceId: json['deviceId'] as String? ?? '',
      token: json['token'] as String? ?? '',
      name: json['name'] as String? ?? '',
    );
  }
}

class V3ExecutionEvent {
  final String type;
  final String requestId;
  final String state;
  final String? timestamp;

  const V3ExecutionEvent({
    required this.type,
    required this.requestId,
    required this.state,
    this.timestamp,
  });

  factory V3ExecutionEvent.fromJson(Map<String, dynamic> json) {
    return V3ExecutionEvent(
      type: json['type'] as String? ?? 'execution_state_changed',
      requestId: json['requestId'] as String? ?? '',
      state: json['state'] as String? ?? 'Unknown',
      timestamp: json['timestamp'] as String?,
    );
  }
}
