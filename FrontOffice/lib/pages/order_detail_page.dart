import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/models/order.dart'; 
import 'package:intl/intl.dart'; 
import 'package:frontoffice/widgets/main_bottom_nav.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/pages/payment_page.dart';
import 'package:qr_flutter/qr_flutter.dart';

/// Shows the full detail of a single order, including live queue info.
class OrderDetailPage extends StatefulWidget {
  final String orderId;

  const OrderDetailPage({super.key, required this.orderId});

  @override
  State<OrderDetailPage> createState() => _OrderDetailPageState();
}

/// Backing state that fetches details and handles payment/Qr flows.
class _OrderDetailPageState extends State<OrderDetailPage> {
  final ApiClient _apiClient = ApiClient();
  OrderDetailsDto? _orderDetails;
  OrderProgressDto? _orderProgress;
  bool _isLoading = true;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    _loadDetails();
  }

  /// Fetches both the full order detail and the latest queue progress.
  Future<void> _loadDetails() async {
    final authService = Provider.of<AuthService>(context, listen: false);
    final accessToken = authService.accessToken;

    if (accessToken == null) {
      setState(() {
        _errorMessage = 'Erro de autenticação.';
        _isLoading = false;
      });
      return;
    }

    try {
      final clientId = authService.currentUser?.id;
      if (clientId == null) {
        setState(() {
          _errorMessage = 'Cliente não autenticado.';
          _isLoading = false;
        });
        return;
      }

      final details = await _apiClient.getOrderDetails(clientId, widget.orderId, accessToken);
      OrderProgressDto? progress;
      try {
        final progressList =
            await _apiClient.getOrdersInProgress(clientId, accessToken);
        for (final p in progressList) {
          if (p.id == widget.orderId) {
            progress = p;
            break;
          }
        }
      } catch (_) {
        progress = null;
      }
      
      setState(() {
        _orderDetails = details;
        _orderProgress = progress;
        _isLoading = false;
      });
    } catch (e) {
      setState(() {
        _errorMessage = e.toString();
        _isLoading = false;
      });
    }
  }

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
                    'Pedido',
                    style: TextStyle(
                      fontSize: 28,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 8),
              Expanded(
                child: _isLoading
                    ? const Center(child: CircularProgressIndicator())
                    : _errorMessage != null
                        ? Center(child: Text('Erro: $_errorMessage'))
                        : _orderDetails == null
                            ? const Center(
                                child: Text('Detalhes não encontrados.'),
                              )
                            : _buildDetailsView(_orderDetails!),
              ),
            ],
          ),
        ),
      ),
      bottomNavigationBar: MainBottomNav(
        currentItem: MainBottomNavItem.account,
        onItemSelected: _handleNavigation,
      ),
    );
  }

  /// Main detail UI once the order payload is available.
  Widget _buildDetailsView(OrderDetailsDto details) {
    final formatter = DateFormat('dd/MM/yyyy HH:mm');
    final currencyFormatter = NumberFormat.currency(locale: 'pt_PT', symbol: '€');

    final queuePosition =
        _orderProgress?.queuePosition != null ? '${_orderProgress!.queuePosition}' : '—';
    final etaText = _orderProgress?.etaMinutes != null
        ? '${_orderProgress!.etaMinutes} min'
        : '—';

    return SingleChildScrollView(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            width: double.infinity,
            padding: const EdgeInsets.all(24),
            decoration: BoxDecoration(
              color: const Color(0xFFF5EFFB),
              borderRadius: BorderRadius.circular(24),
            ),
            child: Column(
              children: [
                if (details.status == 'WAIT_PAY')
                  Column(
                    children: [
                      const Icon(
                        Icons.payment,
                        size: 120,
                        color: Colors.orange,
                      ),
                      const SizedBox(height: 24),
                      const Text(
                        'Aguardando Pagamento',
                        style: TextStyle(
                          fontSize: 18,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                      const SizedBox(height: 16),
                      ElevatedButton(
                        onPressed: () => _navigateToPayment(details),
                        style: ElevatedButton.styleFrom(
                          backgroundColor: const Color(0xFF6C47FF),
                          padding: const EdgeInsets.symmetric(
                            horizontal: 32,
                            vertical: 16,
                          ),
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(14),
                          ),
                        ),
                        child: const Text(
                          'Efetuar Pagamento',
                          style: TextStyle(
                            fontSize: 16,
                            fontWeight: FontWeight.w600,
                            color: Colors.white,
                          ),
                        ),
                      ),
                    ],
                  )
                else
                  QrImageView(
                    data: '${widget.orderId}.${details.pickupCode}',
                    version: QrVersions.auto,
                    size: 180.0,
                    backgroundColor: Colors.white,
                  ),
                const SizedBox(height: 16),
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
                  decoration: BoxDecoration(
                    border: Border.all(color: const Color(0xFFB5B1C7)),
                    borderRadius: BorderRadius.circular(14),
                    color: Colors.white,
                  ),
                  child: Text(
                    'Código de levantamento: ${details.pickupCode}',
                    style: const TextStyle(
                      fontSize: 16,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                ),
                const SizedBox(height: 20),
                _InfoRow(label: 'Lugar na fila', value: queuePosition),
                const SizedBox(height: 8),
                _InfoRow(label: 'Tempo estimado', value: etaText),
              ],
            ),
          ),
          const SizedBox(height: 24),
          Text(
            details.standName ?? 'Stand',
            style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w600),
          ),
          const SizedBox(height: 4),
          Text(
            'Estado: ${details.status}',
            style: const TextStyle(color: Color(0xFF8E8A9E)),
          ),
          Text(
            'Data: ${formatter.format(details.placedAt)}',
            style: const TextStyle(color: Color(0xFF8E8A9E)),
          ),
          const SizedBox(height: 16),
          const Text(
            'Itens',
            style: TextStyle(fontSize: 18, fontWeight: FontWeight.w600),
          ),
          const SizedBox(height: 12),
          ...details.items.map(
            (item) => Container(
              margin: const EdgeInsets.only(bottom: 10),
              padding: const EdgeInsets.all(14),
              decoration: BoxDecoration(
                color: const Color(0xFFF4F1F8),
                borderRadius: BorderRadius.circular(16),
              ),
              child: Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          item.productName ?? 'Produto',
                          style: const TextStyle(
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text('${item.quantity}x',
                            style:
                                const TextStyle(color: Color(0xFF8E8A9E))),
                      ],
                    ),
                  ),
                  Text(
                    currencyFormatter.format(item.lineTotal),
                    style: const TextStyle(
                        fontWeight: FontWeight.w600, fontSize: 16),
                  ),
                ],
              ),
            ),
          ),
          const SizedBox(height: 12),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text('Total',
                  style: TextStyle(fontSize: 20, fontWeight: FontWeight.bold)),
              Text(
                currencyFormatter.format(details.totalAmount),
                style: const TextStyle(
                  fontSize: 22,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }

  /// Handles taps on the global bottom navigation bar.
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

  /// Returns to the event selector, clearing the stack.
  void _navigateToEventList() {
    Navigator.of(context).pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const EventSelectionPage()),
      (route) => false,
    );
  }

  /// Opens the payment page for pending orders and refreshes afterwards.
  Future<void> _navigateToPayment(OrderDetailsDto details) async {
    final authService = Provider.of<AuthService>(context, listen: false);
    final accessToken = authService.accessToken;

    if (accessToken == null) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Erro de autenticação.')),
      );
      return;
    }

    final result = await Navigator.of(context).push(
      MaterialPageRoute(
        builder: (_) => PaymentPage(
          orderId: widget.orderId,
          totalAmount: details.totalAmount,
          authToken: accessToken,
        ),
      ),
    );

    if (result == true) {
      _loadDetails();
    }
  }
}

/// Small helper widget to display a labelled value.
class _InfoRow extends StatelessWidget {
  final String label;
  final String value;

  const _InfoRow({required this.label, required this.value});

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Text(
          label,
          style: const TextStyle(color: Color(0xFF8E8A9E)),
        ),
        Text(
          value,
          style: const TextStyle(
            fontSize: 18,
            fontWeight: FontWeight.w600,
          ),
        ),
      ],
    );
  }
}