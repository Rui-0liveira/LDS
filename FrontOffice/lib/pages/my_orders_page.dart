import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/models/order.dart';
import 'package:frontoffice/pages/order_detail_page.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/widgets/main_bottom_nav.dart';
import 'package:intl/intl.dart';

/// Supported filters exposed above the orders list.
enum OrderFilter { all, ongoing }

/// Lists the client's order history with filtering and sorting.
class MyOrdersPage extends StatefulWidget {
  const MyOrdersPage({super.key});

  @override
  State<MyOrdersPage> createState() => _MyOrdersPageState();
}

/// Backing state for [MyOrdersPage], handling API calls and UI state.
class _MyOrdersPageState extends State<MyOrdersPage> {
  final ApiClient _apiClient = ApiClient();
  List<dynamic> _orders = [];
  bool _isLoading = true;
  String? _errorMessage;
  
  OrderFilter _currentFilter = OrderFilter.all;
  final DateFormat _dateFormatter = DateFormat('dd/MM/yyyy HH:mm');
  bool _sortDescending = true;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _loadOrders());
  }

  /// Retrieves orders from the API according to the active filter.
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
        _sortOrders();
      });
    } catch (e) {
      setState(() {
        _errorMessage = 'Não foi possível carregar as encomendas: $e';
        _isLoading = false;
      });
    }
  }
  
  /// Updates the filter chip selection and reloads results.
  void _setFilter(OrderFilter filter) {
    if (_currentFilter != filter) {
      setState(() {
        _currentFilter = filter;
      });
      _loadOrders();
    }
  }

  @override
  Widget build(BuildContext context) {
    final navigator = Navigator.maybeOf(context);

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
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 16.0),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.spaceEvenly,
                  children: [
                    ChoiceChip(
                      label: const Text('Mais recente'),
                      selected: _sortDescending,
                      onSelected: (_) => _setSortOrder(true),
                    ),
                    ChoiceChip(
                      label: const Text('Mais antigo'),
                      selected: !_sortDescending,
                      onSelected: (_) => _setSortOrder(false),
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

                                            final dateText = _formatOrderDate(order);

                                            return Card(
                                              margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                                              child: ListTile(
                                                title: Text(titleText),
                                                subtitle: Text('Status: $statusText'),
                                                trailing: Column(
                                                  mainAxisAlignment: MainAxisAlignment.center,
                                                  crossAxisAlignment: CrossAxisAlignment.end,
                                                  children: [
                                                    if (dateText != null)
                                                      Text(
                                                        dateText,
                                                        style: const TextStyle(
                                                          fontSize: 12,
                                                          fontWeight: FontWeight.w600,
                                                        ),
                                                      ),
                                                    const SizedBox(height: 4),
                                                    const Icon(Icons.arrow_forward_ios, size: 16),
                                                  ],
                                                ),
                                                onTap: () {
                                                  if (orderId.isEmpty || navigator == null) return;
                                                  navigator.push(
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

  /// Handles taps from the persistent bottom navigation.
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

  /// Returns to the event selector, clearing the back stack.
  void _navigateToEventList() {
    Navigator.of(context).pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const EventSelectionPage()),
      (route) => false,
    );
  }

  /// Returns a friendly timestamp if the order has `placedAt` data.
  String? _formatOrderDate(dynamic order) {
    DateTime? placedAt;

    if (order is OrderSummaryDto) {
      placedAt = order.placedAt;
    } else if (order is Map && order['placedAt'] != null) {
      final value = order['placedAt'];
      if (value is DateTime) {
        placedAt = value;
      } else if (value is String) {
        placedAt = DateTime.tryParse(value);
      }
    }

    return placedAt != null ? _dateFormatter.format(placedAt) : null;
  }

  /// Sorts the `_orders` collection according to [_sortDescending].
  void _sortOrders() {
    _orders.sort((a, b) {
      final aDate = _extractPlacedAt(a);
      final bDate = _extractPlacedAt(b);

      if (aDate == null && bDate == null) return 0;
      if (aDate == null) return _sortDescending ? 1 : -1;
      if (bDate == null) return _sortDescending ? -1 : 1;

      final comparison = aDate.compareTo(bDate);
      return _sortDescending ? -comparison : comparison;
    });
  }

  /// Extracts the `placedAt` field regardless of response shape.
  DateTime? _extractPlacedAt(dynamic order) {
    if (order is OrderSummaryDto) return order.placedAt;
    if (order is Map && order['placedAt'] != null) {
      final value = order['placedAt'];
      if (value is DateTime) return value;
      if (value is String) return DateTime.tryParse(value);
    }
    return null;
  }

  /// Toggles the chronological sort and reorders the in-memory list.
  void _setSortOrder(bool descending) {
    if (_sortDescending == descending) return;
    setState(() {
      _sortDescending = descending;
      _sortOrders();
    });
  }
}