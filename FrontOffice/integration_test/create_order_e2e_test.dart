import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:frontoffice/main.dart' as app; 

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

  testWidgets('E2E: Login, Selecao de Evento, Compra de Produto', (WidgetTester tester) async {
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

    final addBtn = find.byIcon(Icons.add).first;
    await tester.tap(addBtn);
    
    await tester.pumpAndSettle(const Duration(seconds: 5)); 

    final cartBtn = find.byIcon(Icons.shopping_bag_outlined);
    await tester.tap(cartBtn);
    
    await waitFor(tester, find.text('Carrinho'));

    final checkoutBtn = find.textContaining('Check-out');
    await tester.ensureVisible(checkoutBtn);
    await tester.tap(checkoutBtn);
    
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();

    if (find.text('Carrinho').evaluate().isNotEmpty) {
      await tester.tap(checkoutBtn);
      await tester.pumpAndSettle();
    }

    bool encontrouResultado = false;
    bool deuErro = false;
    final timerEnd = DateTime.now().add(const Duration(seconds: 20));

    while (DateTime.now().isBefore(timerEnd)) {
      await tester.pump(const Duration(milliseconds: 200));

      if (find.text('Resumo do Pagamento').evaluate().isNotEmpty) {
        encontrouResultado = true;
        break;
      }

      if (find.byIcon(Icons.error_outline).evaluate().isNotEmpty) {
        encontrouResultado = true;
        deuErro = true;
        break;
      }
    }

    if (!encontrouResultado) {
      fail('Timeout fatal: Nao saiu do ecra anterior ou o loading bloqueou.');
    }

    if (deuErro) {
      fail('A pagina de pagamento deu erro na API.');
    }

    final payBtn = find.textContaining('Pagar');
    await tester.ensureVisible(payBtn);
    await tester.tap(payBtn);

    bool pagamentoConcluido = false;
    final payTimerEnd = DateTime.now().add(const Duration(seconds: 15));
    
    while (DateTime.now().isBefore(payTimerEnd)) {
      await tester.pump(const Duration(milliseconds: 200));
      if (find.text('Pagamento realizado com sucesso!').evaluate().isNotEmpty) {
        pagamentoConcluido = true;
        break;
      }
      if (find.textContaining('Erro').evaluate().isNotEmpty) {
        fail('Erro no callback de pagamento.');
      }
    }

    if (!pagamentoConcluido) {
       fail('Timeout final a espera da confirmacao.');
    }

    expect(find.text('Pagamento realizado com sucesso!'), findsOneWidget);
  });
}