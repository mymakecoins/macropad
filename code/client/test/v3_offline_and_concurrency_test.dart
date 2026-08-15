import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';
import 'package:macro_pad_client/models/v3/v3_models.dart';
import 'package:macro_pad_client/providers/v3_connection_provider.dart';
import 'package:macro_pad_client/providers/connection_provider.dart';
import 'package:macro_pad_client/widgets/connection_status_indicator.dart';

void main() {
  group('V3 Offline & Concurrency Provider Tests', () {
    late V3ConnectionProvider provider;

    setUp(() {
      provider = V3ConnectionProvider();
    });

    tearDown(() {
      provider.dispose();
    });

    test('Initial state has no notifications and is disconnected', () {
      expect(provider.status, V3ConnectionStatus.disconnected);
      expect(provider.isOffline, false);
      expect(provider.isExecuting, false);
      expect(provider.notificationMessage, isNull);
    });

    test('Simulating offline retains active configuration for read-only navigation', () async {
      provider.simulateOfflineWithConfig(const V3Configuration(
        id: 'cfg-1',
        version: 1,
        pages: [
          V3Page(buttons: [
            V3Button(actions: [V3Action(type: 'keycombo', value: 'Ctrl+C')])
          ])
        ],
      ));

      expect(provider.status, V3ConnectionStatus.offline);
      expect(provider.isOffline, true);
      expect(provider.activeConfiguration, isNotNull);
      expect(provider.activeConfiguration!.id, 'cfg-1');
    });

    test('Executing macro while offline prevents network call and triggers offline notification', () {
      provider.simulateOfflineWithConfig(const V3Configuration(
        id: 'cfg-1',
        version: 1,
        pages: [],
      ));

      final success = provider.executeMacro('macro-copy');

      expect(success, false);
      expect(provider.notificationMessage, contains('Modo Offline (Somente Leitura)'));
    });

    test('Executing macro when already executing triggers concurrency notification', () {
      provider.simulateConnectedState();
      
      final firstResult = provider.executeMacro('macro-copy');
      expect(firstResult, true);
      expect(provider.isExecuting, true);

      final secondResult = provider.executeMacro('macro-paste');
      expect(secondResult, false);
      expect(provider.notificationMessage, contains('Execução em andamento'));
    });

    test('Receiving WebSocket completion event clears active execution state', () {
      provider.simulateConnectedState();
      
      provider.executeMacro('macro-copy');
      expect(provider.isExecuting, true);

      final activeReqId = provider.activeExecutions.keys.first;
      
      provider.handleExecutionEvent(V3ExecutionEvent(
        type: 'execution_state_changed',
        requestId: activeReqId,
        state: 'Completed',
      ));

      expect(provider.isExecuting, false);
      expect(provider.notificationMessage, contains('sucesso'));
    });

    test('Receiving WebSocket failed event clears active execution state and sets notification', () {
      provider.simulateConnectedState();
      
      provider.executeMacro('macro-copy');
      expect(provider.isExecuting, true);

      final activeReqId = provider.activeExecutions.keys.first;
      
      provider.handleExecutionEvent(V3ExecutionEvent(
        type: 'execution_state_changed',
        requestId: activeReqId,
        state: 'Failed',
      ));

      expect(provider.isExecuting, false);
      expect(provider.notificationMessage, contains('Falha'));
    });

    testWidgets('ConnectionStatusIndicator displays Offline Read-Only banner', (WidgetTester tester) async {
      final v3Prov = V3ConnectionProvider();
      v3Prov.simulateOfflineWithConfig(const V3Configuration(id: 'c1', version: 1, pages: []));

      await tester.pumpWidget(
        MultiProvider(
          providers: [
            ChangeNotifierProvider(create: (_) => ConnectionProvider()),
            ChangeNotifierProvider<V3ConnectionProvider>.value(value: v3Prov),
          ],
          child: const MaterialApp(
            home: Scaffold(
              body: ConnectionStatusIndicator(),
            ),
          ),
        ),
      );

      expect(find.text('Modo Offline (Somente Leitura)'), findsOneWidget);
      expect(find.text('Cache'), findsOneWidget);
    });
  });
}
