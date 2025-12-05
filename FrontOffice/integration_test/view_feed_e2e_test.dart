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
    fail('Timeout: O elemento $finder nunca apareceu apos ${timeout.inSeconds} segundos.');
  }
}

void main() {
  final binding = IntegrationTestWidgetsFlutterBinding.ensureInitialized();
  binding.framePolicy = LiveTestWidgetsFlutterBindingFramePolicy.fullyLive;

  testWidgets('E2E: Login -> Localizacao -> Evento -> Stand -> Feed', (WidgetTester tester) async {
    app.main();
    await tester.pumpAndSettle();

    final logoutBtn = find.byTooltip('Terminar sessão');
    if (logoutBtn.evaluate().isNotEmpty) {
      await tester.tap(logoutBtn);
      await tester.pumpAndSettle();
    }

    await tester.enterText(find.widgetWithText(TextFormField, 'Username'), 'duarte@example.com');
    await tester.pump();
    await tester.enterText(find.widgetWithText(TextFormField, 'Password'), '123456');
    await tester.pump();
    await tester.testTextInput.receiveAction(TextInputAction.done);
    await tester.pump();
    
    await tester.tap(find.widgetWithText(ElevatedButton, 'Login'));
    
    await waitFor(tester, find.text('Lista de eventos'));

    final locationBtn = find.byTooltip('Eventos perto de mim');
    await tester.tap(locationBtn);
    await tester.pump(const Duration(seconds: 2)); 

    final eventFinder = find.descendant(of: find.byType(ListView), matching: find.byType(GestureDetector));
    await waitFor(tester, eventFinder); 
    await tester.tap(eventFinder.first);
    
    await waitFor(tester, find.text('Lista de barracas'));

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