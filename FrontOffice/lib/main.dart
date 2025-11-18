import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/pages/stands_page.dart';

void main() {
  runApp(const MyApp());
}

class MyApp extends StatelessWidget {
  const MyApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => EventContext()),
        ChangeNotifierProvider(create: (_) => Cart()),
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

class InitialPage extends StatelessWidget {
  const InitialPage({super.key});

  @override
  Widget build(BuildContext context) {
    return Consumer<EventContext>(
      builder: (context, eventContext, child) {
        // If there's a selected event, go to stands page
        // Otherwise, go to event selection page
        if (eventContext.hasSelectedEvent) {
          return const StandsPage();
        } else {
          return const EventSelectionPage();
        }
      },
    );
  }
}
