// Em: lib/pages/stand_menu_page.dart

import 'package:flutter/material.dart';
import 'package:frontoffice/models/product.dart';
import 'package:frontoffice/pages/cart_page.dart';
import 'package:frontoffice/pages/stand_feed_page.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:provider/provider.dart';

// 1. O Widget Principal (Stateless, para aceitar os parâmetros)
class StandMenuPage extends StatefulWidget {
  final String standId;
  final String standName;
  final bool isStandOpen;

  const StandMenuPage({
    super.key,
    required this.standId,
    required this.standName,
    required this.isStandOpen,
  });

  @override
  State<StandMenuPage> createState() => _StandMenuPageState();
}

// 2. O State (Para gerenciar a chamada à API)
class _StandMenuPageState extends State<StandMenuPage>
    with SingleTickerProviderStateMixin {
  final ApiClient _apiClient = ApiClient();
  List<Product> _menuItems = [];
  bool _isLoading = true;
  String? _errorMessage;
  late final TabController _tabController;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    _loadMenu();
  }

  // Método que chama o serviço e atualiza o estado
  Future<void> _loadMenu() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      // Usamos o widget.standId que foi passado pelo construtor
      final menu = await _apiClient.getMenuByStandId(widget.standId);

      setState(() {
        _menuItems = menu;
        _isLoading = false;
      });
    } catch (e) {
      setState(() {
        _errorMessage = 'Erro ao carregar menu: $e';
        _isLoading = false;
      });
    }
  }

  Future<void> _handleAddProduct(Product product) async {
    if (!product.isActive) return;
    if (!widget.isStandOpen) {
      _showMessage('Este stand está fechado no momento.', isError: true);
      return;
    }

    final cart = context.read<Cart>();

    if (!cart.canAddFromStand(widget.standId) && !cart.isEmpty) {
      final shouldReplace = await showDialog<bool>(
        context: context,
        builder: (context) => AlertDialog(
          title: const Text('Limpar carrinho?'),
          content: const Text(
            'O seu carrinho já tem produtos de outra barraca. Deseja limpar para adicionar este produto?',
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(context).pop(false),
              child: const Text('Cancelar'),
            ),
            TextButton(
              onPressed: () => Navigator.of(context).pop(true),
              child: const Text('Limpar e continuar'),
            ),
          ],
        ),
      );

      if (shouldReplace == true) {
        cart.clear();
      } else {
        _showMessage('Não é possível misturar produtos de stands diferentes.',
            isError: true);
        return;
      }
    }

    final added = cart.addItem(
      standId: widget.standId,
      standName: widget.standName,
      productId: product.id,
      productName: product.name,
      price: product.price,
    );

    if (!mounted) return;

    if (added) {
      _showMessage('${product.name} adicionado ao carrinho.');
    } else {
      _showMessage('Não foi possível adicionar o produto ao carrinho.',
          isError: true);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.standName),
        actions: [
          Consumer<Cart>(
            builder: (context, cart, _) => Padding(
              padding: const EdgeInsets.only(right: 8.0),
              child: Badge(
                isLabelVisible: cart.itemCount > 0,
                label: Text('${cart.itemCount}'),
                child: IconButton(
                  icon: const Icon(Icons.shopping_cart),
                  tooltip: 'Ver carrinho',
                  onPressed: _openCart,
                ),
              ),
            ),

            void _showMessage(String message, {bool isError = false}) {
              if (!mounted) return;
              ScaffoldMessenger.of(context).showSnackBar(
                SnackBar(
                  content: Text(message),
                  backgroundColor: isError ? Colors.red : null,
                ),
              );
            }
          ),
        ],
        bottom: TabBar(
          controller: _tabController,
          tabs: const [Tab(text: 'Menu'), Tab(text: 'Feed')],
        ),
      ),
      body: TabBarView(
        controller: _tabController,
        children: [
          // Menu tab
          _isLoading
              ? const Center(child: CircularProgressIndicator())
              : _errorMessage != null
                  ? Center(child: Text(_errorMessage!))
                  : _menuItems.isEmpty
                      ? const Center(
                          child: Text('Nenhum item de menu disponível.'))
                      : ListView.builder(
                          itemCount: _menuItems.length,
                          itemBuilder: (context, index) {
                            final product = _menuItems[index];
                            return Consumer<Cart>(
                              builder: (context, cart, _) {
                                final quantity = cart.quantityFor(product.id);
                                return Card(
                                  margin: const EdgeInsets.symmetric(
                                      horizontal: 12, vertical: 6),
                                  child: Padding(
                                    padding: const EdgeInsets.all(12.0),
                                    child: Column(
                                      crossAxisAlignment:
                                          CrossAxisAlignment.start,
                                      children: [
                                        Row(
                                          mainAxisAlignment:
                                              MainAxisAlignment.spaceBetween,
                                          children: [
                                            Expanded(
                                              child: Text(
                                                product.name,
                                                style: const TextStyle(
                                                    fontWeight: FontWeight.bold,
                                                    fontSize: 16),
                                              ),
                                            ),
                                            Text(
                                                '€${product.price.toStringAsFixed(2)}',
                                                style: const TextStyle(
                                                    fontSize: 15,
                                                    fontWeight:
                                                        FontWeight.w600)),
                                          ],
                                        ),
                                        const SizedBox(height: 6),
                                        Text(
                                          product.description,
                                          style: TextStyle(
                                            color: product.isActive
                                                ? Colors.black87
                                                : Colors.grey,
                                          ),
                                        ),
                                        const SizedBox(height: 12),
                                        Row(
                                          children: [
                                            if (!widget.isStandOpen)
                                              const Chip(
                                                label: Text('Stand fechado'),
                                                backgroundColor: Colors.grey,
                                              )
                                            else if (!product.isActive)
                                              const Chip(
                                                label: Text('Indisponível'),
                                                backgroundColor:
                                                    Colors.redAccent,
                                                labelStyle: TextStyle(
                                                    color: Colors.white),
                                              ),
                                            const Spacer(),
                                            FilledButton.icon(
                                              icon: const Icon(
                                                  Icons.add_shopping_cart),
                                              label: Text(
                                                quantity > 0
                                                    ? 'Adicionar (+${quantity.toString()})'
                                                    : 'Adicionar',
                                              ),
                                              onPressed: (product.isActive &&
                                                      widget.isStandOpen)
                                                  ? () =>
                                                      _handleAddProduct(product)
                                                  : null,
                                            ),
                                          ],
                                        ),
                                      ],
                                    ),
                                  ),
                                );
                              },
                            );
                          },
                        ),
          // Feed tab
          StandFeedPage(standId: widget.standId),
        ],
      ),
    );
  }

  void _openCart() {
    Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => const CartPage()),
    );
  }
}
