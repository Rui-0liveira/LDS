// EM: lib/pages/my_orders_page.dart (Conteúdo Completo)

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/models/order.dart';
import 'package:frontoffice/pages/order_detail_page.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/widgets/main_bottom_nav.dart';

enum OrderFilter { all, ongoing }

class MyOrdersPage extends StatefulWidget {
  const MyOrdersPage({super.key});

  @override
  State<MyOrdersPage> createState() => _MyOrdersPageState();
}

class _MyOrdersPageState extends State<MyOrdersPage> {
  final ApiClient _apiClient = ApiClient();
  List<dynamic> _orders = [];
  bool _isLoading = true;
  String? _errorMessage;
  
  OrderFilter _currentFilter = OrderFilter.all;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _loadOrders());
  }

  Future<void> _loadOrders() async {
    if (!mounted) return;
    
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    final authService = Provider.of<AuthService>(context, listen: false);
    final clientId = authService.currentUser?.id;
    final accessToken = authService.accessToken;

    if (clientId == null || accessToken == null) {
      setState(() {
        _errorMessage = 'Erro de autenticação: Cliente não identificado.';
        _isLoading = false;
      });
      return;
    }

    try {
      final List<dynamic> fetchedOrders;

      if (_currentFilter == OrderFilter.ongoing) {
        fetchedOrders = await _apiClient.getOrdersInProgress(clientId, accessToken);
      } else {
        fetchedOrders = await _apiClient.getAllOrdersByClient(clientId, accessToken);
      }

      setState(() {
        _orders = fetchedOrders;
        _isLoading = false;
      });
    } catch (e) {
      setState(() {
        _errorMessage = 'Não foi possível carregar as encomendas: $e';
        _isLoading = false;
      });
    }
  }
  
  void _setFilter(OrderFilter filter) {
    if (_currentFilter != filter) {
      setState(() {
        _currentFilter = filter;
      });
      _loadOrders(); // Recarrega os dados com o novo filtro
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('As Minhas Encomendas'),
        actions: [
            IconButton(
                icon: const Icon(Icons.refresh),
                onPressed: _loadOrders,
                tooltip: 'Recarregar',
            ),
        ],
      ),
      body: Column( 
          children: [
              Padding(
                  padding: const EdgeInsets.all(16.0),
                  child: Row(
                      mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                      children: [
                          ChoiceChip(
                              label: const Text('Todas'),
                              selected: _currentFilter == OrderFilter.all,
                              onSelected: (_) => _setFilter(OrderFilter.all),
                          ),
                          ChoiceChip(
                              label: const Text('Em Progresso'),
                              selected: _currentFilter == OrderFilter.ongoing,
                              onSelected: (_) => _setFilter(OrderFilter.ongoing),
                              selectedColor: Colors.blueAccent,
                          ),
                      ],
                  ),
              ),

              Expanded(
                  child: _isLoading
                      ? const Center(child: CircularProgressIndicator())
                      : _errorMessage != null
                          ? Center(child: Text(_errorMessage!))
                          : _orders.isEmpty
                              ? const Center(child: Text('Nenhuma encomenda encontrada.'))
                              : RefreshIndicator(
                                  onRefresh: _loadOrders,
                                  child: ListView.builder(
                                        itemCount: _orders.length,
                                          itemBuilder: (context, index) {
                                            final order = _orders[index];

                                            String orderId;
                                            String statusText;
                                            String titleText;

                                            if (order is OrderProgressDto) {
                                            orderId = order.id;
                                            statusText = 'ONGOING';
                                            titleText = order.name;
                                            } else if (order is OrderSummaryDto) {
                                            orderId = order.id;
                                            statusText = order.status;
                                            titleText = order.standName ?? 'Encomenda';
                                            } else if (order is Map) {
                                            // fallback for raw JSON maps
                                            orderId = order['id']?.toString() ?? '';
                                            statusText = order['status']?.toString() ?? '';
                                            titleText = order['standName']?.toString() ?? 'Encomenda';
                                            } else {
                                            orderId = '';
                                            statusText = '';
                                            titleText = 'Encomenda';
                                            }

                                            return Card(
                                              margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                                              child: ListTile(
                                                title: Text(titleText),
                                                subtitle: Text('Status: $statusText'),

                                                onTap: () {
                                                  if (orderId.isEmpty) return;
                                                  Navigator.of(context).push(
                                                    MaterialPageRoute(
                                                      builder: (context) => OrderDetailPage(orderId: orderId),
                                                    ),
                                                  );
                                                },
                                              ),
                                            );
                                          },
                                  ),
                              ),
              ),
          ],
      ),
      bottomNavigationBar: MainBottomNav(
        currentItem: MainBottomNavItem.account,
        onItemSelected: _handleNavigation,
      ),
    );
  }

  void _handleNavigation(MainBottomNavItem item) {
    if (item == MainBottomNavItem.account) return;

    if (item == MainBottomNavItem.home) {
      _navigateToEventList();
    } else if (item == MainBottomNavItem.map) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Mapa ainda não disponível.')),
      );
    }
  }

  void _navigateToEventList() {
    Navigator.of(context).pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const EventSelectionPage()),
      (route) => false,
    );
  }
}