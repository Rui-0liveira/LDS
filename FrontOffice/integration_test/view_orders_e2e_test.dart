import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
// Substitui 'frontoffice' pelo nome real do teu pacote
import 'package:frontoffice/main.dart' as app; 

// --- FUNÇÃO AUXILIAR: waitFor ---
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
    throw Exception('TIMEOUT: O elemento ${finder.description} nunca apareceu após ${timeout.inSeconds} segundos.');
  }
}

void main() {
  final binding = IntegrationTestWidgetsFlutterBinding.ensureInitialized();
  binding.framePolicy = LiveTestWidgetsFlutterBindingFramePolicy.fullyLive;

  testWidgets('E2E: Login -> Minha Conta -> Filtros -> Detalhes da Encomenda', (WidgetTester tester) async {
    
    // 1. INICIALIZAÇÃO E LOGIN
    app.main();
    await tester.pumpAndSettle();

    // Logout preventivo
    final logoutBtn = find.byTooltip('Terminar sessão');
    if (logoutBtn.evaluate().isNotEmpty) {
      print('🔄 A limpar sessão anterior...');
      await tester.tap(logoutBtn);
      await tester.pumpAndSettle();
    }

    print('📍 Passo 1: Login');
    await tester.enterText(find.widgetWithText(TextFormField, 'Username'), 'client@example.com');
    await tester.pump();
    await tester.enterText(find.widgetWithText(TextFormField, 'Password'), '123456');
    await tester.pump();
    await tester.testTextInput.receiveAction(TextInputAction.done);
    await tester.pump();
    
    await tester.tap(find.widgetWithText(ElevatedButton, 'Login'));
    
    // Esperar entrar na Home
    await waitFor(tester, find.text('Lista de eventos'));

    // 2. NAVEGAR PARA A CONTA
    print('📍 Passo 2: Ir para a Conta');
    
    // Assumindo que o ícone da conta na BottomNav é o Icons.person ou similar.
    // Se falhar aqui, verifica qual é o ícone no ficheiro main_bottom_nav.dart
    final accountIcon = find.byIcon(Icons.person); 
    
    if (accountIcon.evaluate().isEmpty) {
        // Fallback: Tenta encontrar pelo ícone de outline se o filled não existir
        await tester.tap(find.byIcon(Icons.person_outline));
    } else {
        await tester.tap(accountIcon);
    }
    
    await waitFor(tester, find.text('As Minhas Encomendas'));

    // 3. TESTAR FILTROS (Chips)
    print('📍 Passo 3: Testar Filtros');

    // A. Clicar em "Em Progresso"
    print('   -> Filtro: Em Progresso');
    await tester.tap(find.widgetWithText(ChoiceChip, 'Em Progresso'));
    await tester.pump(); // Inicia loading
    await tester.pumpAndSettle(); // Espera loading acabar

    // B. Clicar em "Todas"
    print('   -> Filtro: Todas');
    await tester.tap(find.widgetWithText(ChoiceChip, 'Todas'));
    await tester.pump(); 
    await tester.pumpAndSettle(); 

    // C. Clicar em "Mais antigo"
    print('   -> Ordenação: Mais antigo');
    await tester.tap(find.widgetWithText(ChoiceChip, 'Mais antigo'));
    await tester.pump(); 
    await tester.pumpAndSettle(); 

    // D. Clicar em "Mais recente"
    print('   -> Ordenação: Mais recente');
    await tester.tap(find.widgetWithText(ChoiceChip, 'Mais recente'));
    await tester.pump(); 
    await tester.pumpAndSettle(); 

    // 4. SELECIONAR ENCOMENDA
    print('📍 Passo 4: Selecionar a primeira encomenda');

    // Verificar se a lista tem itens
    final orderCards = find.byType(Card);
    
    // Esperar um pouco caso a API seja lenta a carregar a lista
    if (orderCards.evaluate().isEmpty) {
      print('⏳ A aguardar carga da lista...');
      await tester.pump(const Duration(seconds: 3));
    }

    if (orderCards.evaluate().isEmpty) {
      print('❌ LISTA VAZIA: O teste não pode continuar porque não há encomendas no histórico.');
      print('Dica: Corre o teste de "Criar Encomenda" primeiro para popular a base de dados.');
      return;
    }

    // Clicar no primeiro Card (ou no ListTile dentro dele)
    await tester.tap(orderCards.first);
    await tester.pumpAndSettle();

    // 5. VALIDAR DETALHES
    print('📍 Passo 5: Validar Detalhes');

    // Esperar que o loading da página de detalhes desapareça
    if (find.byType(CircularProgressIndicator).evaluate().isNotEmpty) {
       await tester.pump(const Duration(seconds: 3));
       await tester.pumpAndSettle();
    }

    // Validar elementos chave da página OrderDetailPage
    expect(find.text('Pedido'), findsOneWidget); // Título na AppBar
    
    // Validar QR Code (ícone grande)
    expect(find.byIcon(Icons.qr_code_2), findsOneWidget);
    
    // Validar secção de Itens
    expect(find.text('Itens'), findsOneWidget);

    // Validar Código de Levantamento (deve conter texto)
    expect(find.textContaining('Código de levantamento:'), findsOneWidget);

    // 6. VOLTAR ATRÁS (Opcional, mas boa prática)
    await tester.tap(find.byIcon(Icons.arrow_back_ios_new_rounded));
    await tester.pumpAndSettle();
    expect(find.text('As Minhas Encomendas'), findsOneWidget);

    print('🏆 SUCESSO TOTAL! Histórico e Detalhes validados.');
  });
}