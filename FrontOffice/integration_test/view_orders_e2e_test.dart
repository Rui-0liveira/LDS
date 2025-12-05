import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:frontoffice/main.dart' as app; 
import 'package:qr_flutter/qr_flutter.dart';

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

  testWidgets('E2E: Login -> Minha Conta -> Filtros -> Detalhes da Encomenda', (WidgetTester tester) async {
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

    final accountIcon = find.byIcon(Icons.person); 
    
    if (accountIcon.evaluate().isEmpty) {
        await tester.tap(find.byIcon(Icons.person_outline));
    } else {
        await tester.tap(accountIcon);
    }
    
    await waitFor(tester, find.text('As Minhas Encomendas'));

    await tester.tap(find.widgetWithText(ChoiceChip, 'Em Progresso'));
    await tester.pumpAndSettle();

    await tester.tap(find.widgetWithText(ChoiceChip, 'Todas'));
    await tester.pumpAndSettle(); 

    await tester.tap(find.widgetWithText(ChoiceChip, 'Mais antigo'));
    await tester.pumpAndSettle(); 

    await tester.tap(find.widgetWithText(ChoiceChip, 'Mais recente'));
    await tester.pumpAndSettle(); 

    final orderCards = find.byType(Card);
    
    if (orderCards.evaluate().isEmpty) {
      await tester.pump(const Duration(seconds: 3));
    }

    if (orderCards.evaluate().isEmpty) {
      fail('LISTA VAZIA: O teste nao pode continuar porque nao ha encomendas no historico.');
    }

    await tester.tap(orderCards.first);
    await tester.pumpAndSettle();

    if (find.byType(CircularProgressIndicator).evaluate().isNotEmpty) {
       await tester.pump(const Duration(seconds: 3));
       await tester.pumpAndSettle();
    }

    expect(find.text('Pedido'), findsOneWidget); 
    expect(find.byType(QrImageView), findsOneWidget);
    expect(find.text('Itens'), findsOneWidget);
    expect(find.textContaining('Código de levantamento:'), findsOneWidget);

    await tester.tap(find.byIcon(Icons.arrow_back_ios_new_rounded));
    await tester.pumpAndSettle();
    expect(find.text('As Minhas Encomendas'), findsOneWidget);
  });
}