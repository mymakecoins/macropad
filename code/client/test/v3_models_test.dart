import 'package:flutter_test/flutter_test.dart';
import 'package:macro_pad_client/models/v3/v3_models.dart';

void main() {
  group('V3 Models Tests', () {
    test('V3Configuration parses server json contract correctly', () {
      final json = {
        'id': '018f5f62-8e9b-72f0-a104-8fbfcd76cc30',
        'version': 2,
        'pages': [
          {
            'buttons': [
              {
                'actions': [
                  {'type': 'keyboardShortcut', 'value': 'Ctrl+T'}
                ]
              }
            ]
          }
        ]
      };

      final config = V3Configuration.fromJson(json);

      expect(config.id, '018f5f62-8e9b-72f0-a104-8fbfcd76cc30');
      expect(config.version, 2);
      expect(config.pages.length, 1);
      expect(config.pages[0].buttons[0].actions[0].type, 'keyboardShortcut');
      expect(config.pages[0].buttons[0].actions[0].value, 'Ctrl+T');
    });

    test('V3PairingData parses QR code string correctly', () {
      const qrData = 'macropad://pairing?sessionId=11111111-1111-1111-1111-111111111111&rawSecret=secret123&cert=SHA256:ABC';

      final pairingData = V3PairingData.parse(qrData);

      expect(pairingData.sessionId, '11111111-1111-1111-1111-111111111111');
      expect(pairingData.rawSecret, 'secret123');
      expect(pairingData.certificateFingerprint, 'SHA256:ABC');
    });

    test('V3ClaimResult parses claim response correctly', () {
      final json = {
        'deviceId': '22222222-2222-2222-2222-222222222222',
        'token': 'bearer_token_xyz',
        'name': 'Pixel 8'
      };

      final claim = V3ClaimResult.fromJson(json);

      expect(claim.deviceId, '22222222-2222-2222-2222-222222222222');
      expect(claim.token, 'bearer_token_xyz');
      expect(claim.name, 'Pixel 8');
    });

    test('V3ExecutionEvent parses websocket event contract correctly', () {
      final json = {
        'type': 'execution_state_changed',
        'requestId': '33333333-3333-3333-3333-333333333333',
        'state': 'Completed',
        'timestamp': '2026-08-14T17:00:00Z'
      };

      final event = V3ExecutionEvent.fromJson(json);

      expect(event.type, 'execution_state_changed');
      expect(event.requestId, '33333333-3333-3333-3333-333333333333');
      expect(event.state, 'Completed');
    });
  });
}
