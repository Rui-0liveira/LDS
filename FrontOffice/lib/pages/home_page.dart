// Em: lib/pages/home_page.dart

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/pages/my_orders_page.dart'; 

class HomePage extends StatelessWidget {
  const HomePage({super.key});

  @override
  Widget build(BuildContext context) {
    // Acede ao estado do utilizador para mostrar a saudação
    final authService = Provider.of<AuthService>(context);
    final userName = authService.currentUser?.name ?? authService.currentUser?.email ?? 'Cliente';

    return Scaffold(
      appBar: AppBar(
        title: const Text('Dashboard Cliente'),
        actions: [
          IconButton(
            icon: const Icon(Icons.logout),
            onPressed: authService.logout, 
            tooltip: 'Logout',
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16.0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              'Bem-vindo(a), ${userName}!',
              style: const TextStyle(fontSize: 24, fontWeight: FontWeight.bold),
            ),
            Text(
              'O seu ponto de partida para o evento.',
              style: TextStyle(fontSize: 16, color: Colors.grey[600]),
            ),
            const Divider(height: 40, thickness: 1),

            _buildActionCard(
              context,
              icon: Icons.event,
              title: 'Explorar Eventos',
              subtitle: 'Ver stands e fazer novos pedidos.',
              onTap: () {
                // Navega para a página de seleção de eventos
                Navigator.of(context).push(
                  MaterialPageRoute(
                    builder: (context) => const EventSelectionPage(),
                  ),
                );
              },
            ),
            const SizedBox(height: 16),
            _buildActionCard(
              context,
              icon: Icons.receipt_long,
              title: 'As Minhas Encomendas',
              subtitle: 'Consultar histórico e estado dos pedidos em curso.',
              onTap: () {
                // Navega para a página de encomendas
                Navigator.of(context).push(
                  MaterialPageRoute(
                    builder: (context) => const MyOrdersPage(),
                  ),
                );
              },
            ),
            const SizedBox(height: 16),
            // TODO: Adicionar Card para Publicações/Notícias
          ],
        ),
      ),
    );
  }

  // Widget auxiliar para construir os cartões de ação
  Widget _buildActionCard(BuildContext context, {required IconData icon, required String title, required String subtitle, required VoidCallback onTap}) {
    return Card(
      elevation: 4,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
      child: ListTile(
        leading: Icon(icon, size: 40, color: Theme.of(context).primaryColor),
        title: Text(title, style: const TextStyle(fontWeight: FontWeight.bold)),
        subtitle: Text(subtitle),
        trailing: const Icon(Icons.arrow_forward_ios),
        onTap: onTap,
      ),
    );
  }
}