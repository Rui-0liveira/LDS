import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:frontoffice/main.dart' as app;
import 'package:frontoffice/pages/stand_feed_page.dart';

Future<void> waitFor(WidgetTester tester, Finder finder, {Duration timeout = const Duration(seconds: 20)}) async {
  final end = DateTime.now().add(timeout);
  bool found = false;
  
  while (DateTime.now().isBefore(end)) {
    if (finder.evaluate().isNotEmpty) {
      found = true;
      break; 
    }
    await tester.pump(const Duration(milliseconds: 100));
  }
  
  if (!found) {
    throw Exception('TIMEOUT: O elemento ${finder} nunca apareceu após ${timeout.inSeconds} segundos.');
  }
}

void main() {
  final binding = IntegrationTestWidgetsFlutterBinding.ensureInitialized();
  binding.framePolicy = LiveTestWidgetsFlutterBindingFramePolicy.fullyLive;

  testWidgets('E2E: Login -> Localização -> Evento -> Stand -> Compra', (WidgetTester tester) async {
    
    // 1. INICIALIZAÇÃO
    app.main();
    await tester.pumpAndSettle();

    // Check de Sessão
    final logoutBtn = find.byTooltip('Terminar sessão');
    if (logoutBtn.evaluate().isNotEmpty) {
      print('🔄 A limpar sessão anterior...');
      await tester.tap(logoutBtn);
      await tester.pumpAndSettle();
    }

    // 2. LOGIN
    print('📍 Passo 1: Login');
    await tester.enterText(find.widgetWithText(TextFormField, 'Username'), 'client@example.com');
    await tester.pump();
    await tester.enterText(find.widgetWithText(TextFormField, 'Password'), '123456');
    await tester.pump();
    await tester.testTextInput.receiveAction(TextInputAction.done);
    await tester.pump();
    
    await tester.tap(find.widgetWithText(ElevatedButton, 'Login'));
    
    await waitFor(tester, find.text('Lista de eventos'));

    // 3. EVENTO
    print('📍 Passo 2: Selecionar Evento');
    
    final locationBtn = find.byTooltip('Eventos perto de mim');
    await tester.tap(locationBtn);
    await tester.pump(const Duration(seconds: 2)); 

    final eventFinder = find.descendant(of: find.byType(ListView), matching: find.byType(GestureDetector));
    await waitFor(tester, eventFinder); 
    await tester.tap(eventFinder.first);
    
    await waitFor(tester, find.text('Lista de barracas'));

    // 4. STAND
    print('📍 Passo 3: Escolher Stand');
    final standFinder = find.descendant(of: find.byType(ListView), matching: find.byType(GestureDetector));
    await waitFor(tester, standFinder);
    await tester.tap(standFinder.first);
    
    await waitFor(tester, find.text('Menu'));

    final feedTab = find.text('Feed');
    await waitFor(tester, feedTab);
    await tester.tap(feedTab);
    await tester.pumpAndSettle();

    await waitFor(tester, find.byType(StandFeedPage));
  });
}