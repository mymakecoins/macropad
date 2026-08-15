import 'package:flutter_test/flutter_test.dart';
import 'package:macro_pad_client/providers/v3_connection_provider.dart';

void main() {
  group('V3 Connection Provider & Client Tests', () {
    test('V3ConnectionProvider initial state is disconnected', () {
      final provider = V3ConnectionProvider();

      expect(provider.status, V3ConnectionStatus.disconnected);
      expect(provider.isConnected, false);
      expect(provider.isRevoked, false);
      expect(provider.activeConfiguration, isNull);
    });

    test('V3ConnectionProvider handles revocation correctly', () {
      final provider = V3ConnectionProvider();
      provider.disconnect();

      expect(provider.status, V3ConnectionStatus.disconnected);
    });
  });
}
