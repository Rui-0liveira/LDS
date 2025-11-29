import 'dart:math';

import 'package:flutter/material.dart';
import 'package:geolocator/geolocator.dart';
import 'package:provider/provider.dart';

import 'package:frontoffice/models/order.dart';
import 'package:frontoffice/pages/my_orders_page.dart';
import 'package:frontoffice/pages/payment_page.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/widgets/error_dialog.dart';

enum _CartCompletionAction { stayOnCart, viewOrders }

class CartPage extends StatefulWidget {
  const CartPage({super.key});

  @override
  State<CartPage> createState() => _CartPageState();
}

class _CartPageState extends State<CartPage> {
  final ApiClient _apiClient = ApiClient();
  bool _isSubmitting = false;
  String? _submissionError;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Carrinho'),
      ),
      body: Consumer<Cart>(
        builder: (context, cart, _) {
          if (cart.isEmpty) {
            return _buildEmptyState(context);
          }

          return Column(
            children: [
              Expanded(
                child: ListView.separated(
                  padding: const EdgeInsets.all(12),
                  itemCount: cart.items.length,
                  itemBuilder: (context, index) =>
                      _CartItemCard(item: cart.items[index]),
                  separatorBuilder: (_, __) => const SizedBox(height: 8),
                ),
              ),
              _CartSummary(
                isSubmitting: _isSubmitting,
                submissionError: _submissionError,
                onCheckout: _checkout,
              ),
            ],
          );
        },
      ),
    );
  }

  Widget _buildEmptyState(BuildContext context) {
    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          const Icon(Icons.shopping_cart_outlined,
              size: 48, color: Colors.grey),
          const SizedBox(height: 16),
          const Text('O carrinho está vazio.'),
          const SizedBox(height: 16),
          ElevatedButton(
            onPressed: () => Navigator.of(context).pop(),
            child: const Text('Voltar'),
          ),
        ],
      ),
    );
  }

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

  String _generatePickupCode() {
    final random = Random();
    return random.nextInt(1000000).toString().padLeft(6, '0');
  }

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

  String _extractErrorMessage(Object error) {
    final raw = error.toString();
    final cleaned = raw.replaceFirst(RegExp(r'^Exception:\s*'), '').trim();
    if (cleaned.isEmpty) {
      return 'Ocorreu um erro inesperado. Tente novamente.';
    }
    return cleaned;
  }
}

class _CartItemCard extends StatelessWidget {
  final CartItem item;

  const _CartItemCard({required this.item});

  @override
  Widget build(BuildContext context) {
    final cart = context.read<Cart>();

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12.0),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    item.productName,
                    style: const TextStyle(
                        fontWeight: FontWeight.bold, fontSize: 16),
                  ),
                ),
                Text('€${item.price.toStringAsFixed(2)}'),
              ],
            ),
            const SizedBox(height: 8),
            Row(
              children: [
                IconButton(
                  icon: const Icon(Icons.remove_circle_outline),
                  onPressed: () =>
                      cart.updateQuantity(item.productId, item.quantity - 1),
                ),
                Text('${item.quantity}',
                    style: const TextStyle(
                        fontSize: 16, fontWeight: FontWeight.w600)),
                IconButton(
                  icon: const Icon(Icons.add_circle_outline),
                  onPressed: () =>
                      cart.updateQuantity(item.productId, item.quantity + 1),
                ),
                const Spacer(),
                IconButton(
                  icon: const Icon(Icons.delete_outline),
                  onPressed: () => cart.removeItem(item.productId),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _CartSummary extends StatelessWidget {
  final bool isSubmitting;
  final String? submissionError;
  final Future<void> Function() onCheckout;

  const _CartSummary({
    required this.isSubmitting,
    required this.submissionError,
    required this.onCheckout,
  });

  @override
  Widget build(BuildContext context) {
    final cart = context.watch<Cart>();

    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Theme.of(context).colorScheme.surface,
        boxShadow: const [
          BoxShadow(
              color: Colors.black12, offset: Offset(0, -2), blurRadius: 6),
        ],
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (cart.standName != null)
            Text(
              'Stand: ${cart.standName}',
              style: const TextStyle(fontWeight: FontWeight.bold),
            ),
          const SizedBox(height: 8),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text('Total',
                  style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold)),
              Text('€${cart.totalAmount.toStringAsFixed(2)}',
                  style: const TextStyle(
                      fontSize: 18, fontWeight: FontWeight.bold)),
            ],
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              OutlinedButton.icon(
                icon: const Icon(Icons.clear_all),
                label: const Text('Limpar'),
                onPressed: cart.isEmpty ? null : cart.clear,
              ),
              const Spacer(),
              FilledButton.icon(
                icon: isSubmitting
                    ? const SizedBox(
                        width: 16,
                        height: 16,
                        child: CircularProgressIndicator(
                            strokeWidth: 2, color: Colors.white),
                      )
                    : const Icon(Icons.check_circle_outline),
                label: Text(isSubmitting ? 'Enviando...' : 'Finalizar pedido'),
                onPressed: isSubmitting ? null : () => onCheckout(),
              ),
            ],
          ),
          if (submissionError != null) ...[
            const SizedBox(height: 8),
            Text(
              submissionError!,
              style: const TextStyle(color: Colors.red),
            ),
          ],
        ],
      ),
    );
  }
}
