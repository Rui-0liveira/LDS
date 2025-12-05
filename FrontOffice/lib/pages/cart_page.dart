import 'dart:math';

import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import 'package:provider/provider.dart';

import 'package:frontoffice/models/order.dart';
import 'package:frontoffice/pages/my_orders_page.dart';
import 'package:frontoffice/pages/payment_page.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/widgets/error_dialog.dart';
import 'package:frontoffice/widgets/main_bottom_nav.dart';

/// Modal actions surfaced after a successful checkout.
enum _CartCompletionAction { stayOnCart, viewOrders }

/// Displays the current cart contents and handles order submission.
class CartPage extends StatefulWidget {
  const CartPage({super.key});

  @override
  State<CartPage> createState() => _CartPageState();
}

/// Internal state responsible for orchestrating cart mutations.
class _CartPageState extends State<CartPage> {
  final ApiClient _apiClient = ApiClient();
  bool _isSubmitting = false;
  String? _submissionError;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: Colors.white,
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  IconButton(
                    icon: const Icon(Icons.arrow_back_ios_new_rounded),
                    onPressed: () => Navigator.of(context).pop(),
                  ),
                  const SizedBox(width: 8),
                  const Text(
                    'Carrinho',
                    style: TextStyle(
                      fontSize: 28,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 8),
              Expanded(
                child: Consumer<Cart>(
                  builder: (context, cart, _) {
                    if (cart.isEmpty) {
                      return _buildEmptyState(context);
                    }

                    return Column(
                      children: [
                        Expanded(
                          child: ListView.separated(
                            padding: const EdgeInsets.symmetric(vertical: 16),
                            itemCount: cart.items.length,
                            itemBuilder: (context, index) {
                              final item = cart.items[index];
                              return _CartItemTile(
                                item: item,
                                onIncrement: () => cart.updateQuantity(
                                    item.productId, item.quantity + 1),
                                onDecrement: () => cart.updateQuantity(
                                    item.productId, item.quantity - 1),
                                onRemove: () => cart.removeItem(item.productId),
                              );
                            },
                            separatorBuilder: (_, __) => const SizedBox(height: 12),
                          ),
                        ),
                        _CheckoutPanel(
                          cart: cart,
                          isSubmitting: _isSubmitting,
                          submissionError: _submissionError,
                          onCheckout: _checkout,
                          onClear: cart.clear,
                        ),
                      ],
                    );
                  },
                ),
              ),
            ],
          ),
        ),
      ),
      bottomNavigationBar: MainBottomNav(
        currentItem: MainBottomNavItem.home,
        onItemSelected: _handleNavigation,
      ),
    );
  }

  /// Friendly empty-state shown whenever no cart items are present.
  Widget _buildEmptyState(BuildContext context) {
    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            padding: const EdgeInsets.all(20),
            decoration: BoxDecoration(
              color: const Color(0xFFF5EFFB),
              borderRadius: BorderRadius.circular(18),
            ),
            child: const Icon(Icons.shopping_cart_outlined,
                size: 48, color: Color(0xFF9D95B3)),
          ),
          const SizedBox(height: 16),
          const Text(
            'O carrinho está vazio',
            style: TextStyle(fontSize: 16, fontWeight: FontWeight.w500),
          ),
          const SizedBox(height: 12),
          TextButton(
            onPressed: () => Navigator.of(context).pop(),
            child: const Text('Voltar para o menu'),
          ),
        ],
      ),
    );
  }

  /// Validates the cart, sends the order to the API, and redirects to payment.
  Future<void> _checkout() async {
    final cart = context.read<Cart>();
    final auth = context.read<AuthService>();
    final eventContext = context.read<EventContext>();

    if (cart.isEmpty) {
      _showMessage('Adicione produtos antes de finalizar.');
      return;
    }

    final clientId = auth.currentUser?.id;
    final token = auth.accessToken;
    final eventId = eventContext.selectedEvent?.id;

    if (clientId == null || token == null) {
      _showMessage('É necessário autenticar-se novamente.', isError: true);
      return;
    }

    if (eventId == null) {
      _showMessage('Selecione um evento ativo antes de finalizar.',
          isError: true);
      return;
    }

    setState(() {
      _isSubmitting = true;
      _submissionError = null;
    });

    try {
      final position = await _obtainCurrentPosition();
      final orderItems = cart.items
          .map((item) =>
              OrderItemDto(productId: item.productId, quantity: item.quantity))
          .toList();

      final dto = OrderCreateDto(
        clientId: clientId,
        eventId: eventId,
        items: orderItems,
        pickupCode: _generatePickupCode(),
        clientLat: position.latitude,
        clientLng: position.longitude,
      );

      final response = await _apiClient.createOrder(dto, token);

      final orderId = (response['id'] ?? response['Id'])?.toString();
      if (orderId == null) {
        throw Exception('Resposta inválida do servidor: orderId ausente.');
      }

      if (!mounted) return;

      final pickupCode =
          response['pickupCode'] ?? response['PickupCode'] ?? '------';
      final totalResponse = response['totalAmount'] ??
          response['TotalAmount'] ??
          cart.totalAmount;
      final totalAsDouble =
          (totalResponse is num) ? totalResponse.toDouble() : cart.totalAmount;

      final paymentCompleted = await Navigator.of(context).push<bool>(
        MaterialPageRoute(
          builder: (_) => PaymentPage(
            orderId: orderId,
            totalAmount: totalAsDouble,
            authToken: token,
          ),
        ),
      );

      if (!mounted) return;

      if (paymentCompleted == true) {
        cart.clear();

        final action = await showDialog<_CartCompletionAction>(
          context: context,
          builder: (context) => AlertDialog(
            title: const Text('Pedido pago com sucesso'),
            content: Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text('Código de levantamento: $pickupCode'),
                Padding(
                  padding: const EdgeInsets.only(top: 8.0),
                  child: Text('Total: €${totalAsDouble.toStringAsFixed(2)}'),
                ),
              ],
            ),
            actions: [
              TextButton(
                onPressed: () =>
                    Navigator.of(context).pop(_CartCompletionAction.stayOnCart),
                child: const Text('Continuar'),
              ),
              TextButton(
                onPressed: () =>
                    Navigator.of(context).pop(_CartCompletionAction.viewOrders),
                child: const Text('Ver encomendas'),
              ),
            ],
          ),
        );

        if (!mounted) return;

        if (action == _CartCompletionAction.viewOrders) {
          Navigator.of(context).pushReplacement(
            MaterialPageRoute(builder: (_) => const MyOrdersPage()),
          );
        } else {
          Navigator.of(context).pop();
        }
      } else {
        _showMessage('Pagamento cancelado ou por concluir.', isError: true);
      }
    } catch (e) {
      if (!mounted) return;
      final friendly = _extractErrorMessage(e);
      setState(() {
        _submissionError = friendly;
      });
      _showMessage(friendly, isError: true);
    } finally {
      if (mounted) {
        setState(() {
          _isSubmitting = false;
        });
      }
    }
  }

  /// Requests the device location; throws if permissions are missing.
  Future<Position> _obtainCurrentPosition() async {
    final serviceEnabled = await Geolocator.isLocationServiceEnabled();
    if (!serviceEnabled) {
      throw Exception('Serviços de localização desativados.');
    }

    var permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
      if (permission == LocationPermission.denied) {
        throw Exception('Permissão de localização negada.');
      }
    }

    if (permission == LocationPermission.deniedForever) {
      throw Exception('Permissão de localização negada permanentemente.');
    }

    return Geolocator.getCurrentPosition(
        desiredAccuracy: LocationAccuracy.high);
  }

  /// Generates the client-facing pickup token required at the stand.
  String _generatePickupCode() {
    final random = Random();
    return random.nextInt(1000000).toString().padLeft(6, '0');
  }

  /// Centralised helper for surfacing snack bars or blocking dialogs.
  void _showMessage(String message, {bool isError = false}) {
    if (!mounted) return;

    if (isError) {
      ErrorDialog.show(context, message);
      return;
    }

    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(message),
        backgroundColor: null,
      ),
    );
  }

  /// Removes the `Exception:` prefix that Dart adds to thrown values.
  String _extractErrorMessage(Object error) {
    final raw = error.toString();
    final cleaned = raw.replaceFirst(RegExp(r'^Exception:\s*'), '').trim();
    if (cleaned.isEmpty) {
      return 'Ocorreu um erro inesperado. Tente novamente.';
    }
    return cleaned;
  }

  /// Handles taps on the persistent bottom navigation bar.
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

  /// Resets the navigation stack and shows the event selector.
  void _navigateToEventList() {
    Navigator.of(context).pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const EventSelectionPage()),
      (route) => false,
    );
  }
}

/// Visual tile for a single cart item with quantity controls.
class _CartItemTile extends StatelessWidget {
  final CartItem item;
  final VoidCallback onIncrement;
  final VoidCallback onDecrement;
  final VoidCallback onRemove;

  const _CartItemTile({
    required this.item,
    required this.onIncrement,
    required this.onDecrement,
    required this.onRemove,
  });

  @override
  Widget build(BuildContext context) {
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
                Row(
                  children: [
                    Expanded(
                      child: Text(
                        item.productName,
                        style: const TextStyle(
                          fontSize: 16,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                    GestureDetector(
                      onTap: onRemove,
                      child: const Icon(Icons.close, size: 18, color: Color(0xFF9D95B3)),
                    ),
                  ],
                ),
                const SizedBox(height: 4),
                Text(
                  '€${item.price.toStringAsFixed(2)}',
                  style: const TextStyle(
                    fontSize: 15,
                    fontWeight: FontWeight.w500,
                  ),
                ),
                const SizedBox(height: 10),
                Row(
                  children: [
                    _QuantityChip(icon: Icons.remove, onTap: onDecrement),
                    Padding(
                      padding: const EdgeInsets.symmetric(horizontal: 12),
                      child: Text(
                        '${item.quantity}',
                        style: const TextStyle(
                          fontSize: 16,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                    _QuantityChip(icon: Icons.add, onTap: onIncrement),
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

/// Rounded icon button used to adjust the quantity.
class _QuantityChip extends StatelessWidget {
  final IconData icon;
  final VoidCallback onTap;

  const _QuantityChip({required this.icon, required this.onTap});

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        width: 36,
        height: 36,
        decoration: BoxDecoration(
          color: Colors.black,
          borderRadius: BorderRadius.circular(12),
        ),
        child: Icon(icon, color: Colors.white, size: 18),
      ),
    );
  }
}

/// Summary section fixed to the bottom of the cart page.
class _CheckoutPanel extends StatelessWidget {
  final Cart cart;
  final bool isSubmitting;
  final String? submissionError;
  final Future<void> Function() onCheckout;
  final VoidCallback onClear;

  const _CheckoutPanel({
    required this.cart,
    required this.isSubmitting,
    required this.submissionError,
    required this.onCheckout,
    required this.onClear,
  });

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        if (cart.standName != null)
          Text(
            'Barraca: ${cart.standName}',
            style: const TextStyle(fontWeight: FontWeight.w600),
          ),
        const SizedBox(height: 8),
        Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: [
            const Text('Total',
                style: TextStyle(fontSize: 18, fontWeight: FontWeight.w600)),
            Text('€${cart.totalAmount.toStringAsFixed(2)}',
                style:
                    const TextStyle(fontSize: 20, fontWeight: FontWeight.bold)),
          ],
        ),
        const SizedBox(height: 12),
        Row(
          children: [
            TextButton(
              onPressed: cart.isEmpty ? null : onClear,
              child: const Text('Limpar tudo'),
            ),
            const Spacer(),
          ],
        ),
        ElevatedButton(
          onPressed: isSubmitting ? null : () => onCheckout(),
          style: ElevatedButton.styleFrom(
            backgroundColor: Colors.black,
            foregroundColor: Colors.white,
            padding: const EdgeInsets.symmetric(vertical: 16),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(14),
            ),
          ),
          child: isSubmitting
              ? const SizedBox(
                  width: 20,
                  height: 20,
                  child: CircularProgressIndicator(
                    strokeWidth: 2,
                    color: Colors.white,
                  ),
                )
              : Text(
                  'Check-out (Total €${cart.totalAmount.toStringAsFixed(2)})',
                  style: const TextStyle(
                    fontSize: 16,
                    fontWeight: FontWeight.w600,
                  ),
                ),
        ),
        if (submissionError != null) ...[
          const SizedBox(height: 8),
          Text(
            submissionError!,
            style: const TextStyle(color: Colors.red),
            textAlign: TextAlign.center,
          ),
        ],
      ],
    );
  }
}
