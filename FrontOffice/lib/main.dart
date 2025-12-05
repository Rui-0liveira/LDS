import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/pages/login_page.dart';
import 'package:frontoffice/pages/event_selection_page.dart';

void main() {
  runApp(const MyApp());
}

/// Root widget configuring providers and the global theme.
class MyApp extends StatelessWidget {
  const MyApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => EventContext()),
        ChangeNotifierProvider(create: (_) => Cart()),
        ChangeNotifierProvider(create: (_) => AuthService()),
      ],
      child: MaterialApp(
        title: 'FrontOffice',
        theme: ThemeData(
          primarySwatch: Colors.blue,
          useMaterial3: true,
        ),
        home: const InitialPage(),
      ),
    );
  }
}

/// Chooses between login flow and the main event selector.
class InitialPage extends StatelessWidget {
  const InitialPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Consumer2<EventContext, AuthService>(
      builder: (context, eventContext, authService, child) {
        
        if (!authService.isAuthenticated) {
          return const LoginPage();
        }

        return const EventSelectionPage();
      },
    );
  }
}
