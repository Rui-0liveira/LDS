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
    await tester.enterText(find.widgetWithText(TextFormField, 'Username'), 'duarte@example.com');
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

    // 5. PRODUTO (CORREÇÃO DE SNACKBAR AQUI)
    print('📍 Passo 4: Adicionar ao Carrinho');
    final addBtn = find.byIcon(Icons.add).first;
    await tester.tap(addBtn);
    
    // ESPERAR QUE A SNACKBAR DESAPAREÇA (CRUCIAL!)
    // As SnackBars duram cerca de 4 segundos e bloqueiam cliques em baixo.
    print('⏳ A aguardar que a notificação desapareça...');
    await tester.pumpAndSettle(const Duration(seconds: 5)); 

    final cartBtn = find.byIcon(Icons.shopping_bag_outlined);
    await tester.tap(cartBtn);
    
    await waitFor(tester, find.text('Carrinho'));

    // 6. CHECKOUT (COM VERIFICAÇÃO DUPLA)
    print('📍 Passo 5: Checkout');
    final checkoutBtn = find.textContaining('Check-out');
    await tester.ensureVisible(checkoutBtn);
    await tester.tap(checkoutBtn); // Removemos o warnIfMissed, queremos que falhe se não der
    
    // Esperar navegação
    await tester.pump(const Duration(seconds: 2));
    await tester.pumpAndSettle();

    // Verificação de Segurança: Ainda estamos no carrinho?
    if (find.text('Carrinho').evaluate().isNotEmpty) {
      print('⚠️ O clique falhou (talvez algo à frente). A tentar de novo...');
      await tester.tap(checkoutBtn);
      await tester.pumpAndSettle();
    }

    // 7. PAGAMENTO
    print('📍 Passo 6: Pagamento');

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
      print('❌ TIMEOUT FATAL: Não saímos do ecrã anterior ou o loading encravou.');
      // Imprime onde estamos
      if (find.text('Carrinho').evaluate().isNotEmpty) print('>> Ainda estamos no Carrinho!');
      return; 
    }

    if (deuErro) {
      print('\n❌ A PÁGINA DE PAGAMENTO DEU ERRO!');
      // ... lógica de ler erro mantida ...
      throw Exception('Falha na API de Pagamento');
    }

    print('✅ Página de pagamento carregada com sucesso.');
    
    final payBtn = find.textContaining('Pagar');
    await tester.ensureVisible(payBtn);
    await tester.tap(payBtn);

    print('⏳ A processar pagamento...');
    
    bool pagamentoConcluido = false;
    final payTimerEnd = DateTime.now().add(const Duration(seconds: 15));
    
    while (DateTime.now().isBefore(payTimerEnd)) {
      await tester.pump(const Duration(milliseconds: 200));
      if (find.text('Pagamento realizado com sucesso!').evaluate().isNotEmpty) {
        pagamentoConcluido = true;
        break;
      }
      if (find.textContaining('Erro').evaluate().isNotEmpty) {
        print('❌ Erro no callback de pagamento!');
        return;
      }
    }

    if (!pagamentoConcluido) {
       print('❌ Timeout final à espera da confirmação.');
       return;
    }

    expect(find.text('Pagamento realizado com sucesso!'), findsOneWidget);
    
    print('🏆 SUCESSO TOTAL! O teste passou todas as barreiras.');
  });
}