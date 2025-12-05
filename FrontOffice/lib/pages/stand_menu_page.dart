import 'package:flutter/material.dart';
import 'package:frontoffice/models/product.dart';
import 'package:frontoffice/pages/cart_page.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/pages/my_orders_page.dart';
import 'package:frontoffice/pages/stand_feed_page.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/widgets/main_bottom_nav.dart';
import 'package:provider/provider.dart';

/// Shows the catalog and feed for a stand, enabling cart interactions.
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

/// Handles tab navigation, menu fetching, and cart integration.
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

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  /// Pulls the stand menu from the API and updates the current list.
  Future<void> _loadMenu() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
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

  /// Adds a product to the cart, optionally prompting to clear mixed stands.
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
      backgroundColor: Colors.white,
      body: SafeArea(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 16),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  IconButton(
                    icon: const Icon(Icons.arrow_back_ios_new_rounded),
                    onPressed: () => Navigator.of(context).pop(),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          widget.standName,
                          style: TextStyle(
                            fontSize: 26,
                            fontWeight: FontWeight.w600,
                            color: Colors.grey.shade900,
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          widget.isStandOpen ? 'Aberto agora' : 'Fechado',
                          style: TextStyle(
                            color: widget.isStandOpen
                                ? const Color(0xFF2E7D32)
                                : const Color(0xFFD32F2F),
                            fontWeight: FontWeight.w500,
                          ),
                        ),
                      ],
                    ),
                  ),
                  Consumer<Cart>(
                    builder: (context, cart, _) => Badge(
                      isLabelVisible: cart.itemCount > 0,
                      label: Text('${cart.itemCount}'),
                      child: IconButton(
                        icon: const Icon(Icons.shopping_bag_outlined),
                        tooltip: 'Ver carrinho',
                        onPressed: _openCart,
                      ),
                    ),
                  ),
                ],
              ),
            ),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24),
              child: Container(
                padding: const EdgeInsets.all(8),
                decoration: BoxDecoration(
                  color: const Color(0xFFF5EFFB),
                  borderRadius: BorderRadius.circular(14),
                ),
                child: TabBar(
                  controller: _tabController,
                  indicator: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(10),
                  ),
                  indicatorSize: TabBarIndicatorSize.tab,
                  labelColor: const Color(0xFF5E4B9B),
                  unselectedLabelColor: const Color(0xFF8E8A9E),
                  tabs: const [
                    Tab(text: 'Menu'),
                    Tab(text: 'Feed'),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 12),
            Expanded(
              child: TabBarView(
                controller: _tabController,
                children: [
                  _buildMenuBody(),
                  StandFeedPage(standId: widget.standId),
                ],
              ),
            ),
          ],
        ),
      ),
      bottomNavigationBar: MainBottomNav(
        currentItem: MainBottomNavItem.home,
        onItemSelected: _handleNavigation,
      ),
    );
  }

  /// Builds the menu tab body, covering loading/error/empty states.
  Widget _buildMenuBody() {
    if (_isLoading) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_errorMessage != null) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Text(_errorMessage!),
            const SizedBox(height: 16),
            ElevatedButton(
              onPressed: _loadMenu,
              child: const Text('Recarregar'),
            ),
          ],
        ),
      );
    }

    if (_menuItems.isEmpty) {
      return const Center(child: Text('Nenhum item de menu disponível.'));
    }

    return RefreshIndicator(
      onRefresh: _loadMenu,
      child: ListView.separated(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
        itemBuilder: (context, index) {
          final product = _menuItems[index];
          return Consumer<Cart>(
            builder: (context, cart, _) {
              final quantity = cart.quantityFor(product.id);
              return _ProductCard(
                product: product,
                quantity: quantity,
                isStandOpen: widget.isStandOpen,
                onAdd: () => _handleAddProduct(product),
                onRemove: quantity > 0
                    ? () =>
                        cart.updateQuantity(product.id, quantity - 1)
                    : null,
              );
            },
          );
        },
        separatorBuilder: (_, __) => const SizedBox(height: 12),
        itemCount: _menuItems.length,
      ),
    );
  }

  /// Opens the cart page as a new route.
  void _openCart() {
    Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => const CartPage()),
    );
  }

  /// Centralised helper for displaying snack bars.
  void _showMessage(String message, {bool isError = false}) {
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(message),
        backgroundColor: isError ? Colors.red : null,
      ),
    );
  }

  /// Handles taps on the bottom navigation bar.
  void _handleNavigation(MainBottomNavItem item) {
    if (item == MainBottomNavItem.home) {
      _navigateToEventList();
      return;
    } else if (item == MainBottomNavItem.account) {
      Navigator.of(context).push(
        MaterialPageRoute(builder: (_) => const MyOrdersPage()),
      );
    } else if (item == MainBottomNavItem.map) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Mapa ainda não disponível.')),
      );
    }
  }

  /// Resets the stack and goes back to the event selector.
  void _navigateToEventList() {
    Navigator.of(context).pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const EventSelectionPage()),
      (route) => false,
    );
  }
}

/// Card representing a single menu item plus quantity controls.
class _ProductCard extends StatelessWidget {
  final Product product;
  final int quantity;
  final bool isStandOpen;
  final VoidCallback onAdd;
  final VoidCallback? onRemove;

  const _ProductCard({
    required this.product,
    required this.quantity,
    required this.isStandOpen,
    required this.onAdd,
    this.onRemove,
  });

  @override
  Widget build(BuildContext context) {
    final isAvailable = product.isActive && isStandOpen;
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: const Color(0xFFF4F1F8),
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: const Color(0xFFE2DCEC)),
      ),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            width: 56,
            height: 56,
            decoration: BoxDecoration(
              color: Colors.white,
              borderRadius: BorderRadius.circular(14),
            ),
            child: const Icon(Icons.image_outlined, color: Color(0xFFB5B1C7)),
          ),
          const SizedBox(width: 14),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  product.name,
                  style: const TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.w600,
                  ),
                ),
                const SizedBox(height: 4),
                Text(
                  product.description,
                  style: TextStyle(
                    color:
                        isAvailable ? const Color(0xFF5C5A65) : Colors.grey,
                  ),
                ),
                const SizedBox(height: 10),
                Row(
                  children: [
                    Text(
                      '€${product.price.toStringAsFixed(2)}',
                      style: const TextStyle(
                        fontSize: 16,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                    const Spacer(),
                    _QuantityButton(
                      icon: Icons.remove,
                      onTap: quantity > 0 ? onRemove : null,
                    ),
                    Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 8),
                      child: Text(
                        '$quantity',
                        style: const TextStyle(
                          fontSize: 16,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                    _QuantityButton(
                      icon: Icons.add,
                      onTap: isAvailable ? onAdd : null,
                    ),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

/// Small rounded icon button used for +/- quantity actions.
class _QuantityButton extends StatelessWidget {
  final IconData icon;
  final VoidCallback? onTap;

  const _QuantityButton({required this.icon, required this.onTap});

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        width: 32,
        height: 32,
        decoration: BoxDecoration(
          color: onTap == null ? const Color(0xFFE2DCEC) : Colors.black,
          borderRadius: BorderRadius.circular(10),
        ),
        child: Icon(
          icon,
          color: onTap == null ? const Color(0xFFB5B1C7) : Colors.white,
          size: 16,
        ),
      ),
    );
  }
}
