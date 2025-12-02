import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:frontoffice/main.dart' as app; 

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  testWidgets('Teste de Login: Preencher e Submeter', (WidgetTester tester) async {

    app.main();
    
    await tester.pumpAndSettle();

    final emailFinder = find.widgetWithText(TextFormField, 'Username');
    
    final passwordFinder = find.widgetWithText(TextFormField, 'Password');
    
    final loginBtnFinder = find.widgetWithText(ElevatedButton, 'Login');

    expect(emailFinder, findsOneWidget);
    expect(loginBtnFinder, findsOneWidget);

    await tester.enterText(emailFinder, 'duarte@example.com');
    await tester.pump(); 

    await tester.enterText(passwordFinder, '123456');
    await tester.pump();

    await tester.testTextInput.receiveAction(TextInputAction.done);
    await tester.pumpAndSettle();

    await tester.tap(loginBtnFinder);

    await tester.pumpAndSettle();

  });
}