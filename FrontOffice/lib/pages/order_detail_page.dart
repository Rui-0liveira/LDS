// Em: lib/pages/order_detail_page.dart (Conteúdo Completo)

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/models/order.dart'; // Contém OrderDetailDto e OrderItemDto
import 'package:intl/intl.dart'; 

class OrderDetailPage extends StatefulWidget {
  final String orderId;

  const OrderDetailPage({super.key, required this.orderId});

  @override
  State<OrderDetailPage> createState() => _OrderDetailPageState();
}

class _OrderDetailPageState extends State<OrderDetailPage> {
  final ApiClient _apiClient = ApiClient();
  OrderDetailsDto? _orderDetails;
  bool _isLoading = true;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    _loadDetails();
  }

  // 1. Lógica de Busca de Dados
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
      // Obter clientId do utilizador autenticado
      final clientId = authService.currentUser?.id;
      if (clientId == null) {
        setState(() {
          _errorMessage = 'Cliente não autenticado.';
          _isLoading = false;
        });
        return;
      }

      // Chamada segura à API, usando clientId e orderId
      final details = await _apiClient.getOrderDetails(clientId, widget.orderId, accessToken);
      
      setState(() {
        _orderDetails = details;
        _isLoading = false;
      });
    } catch (e) {
      setState(() {
        _errorMessage = e.toString();
        _isLoading = false;
      });
    }
  }

  // 2. O Rosto do Widget
  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Detalhes da Encomenda'),
      ),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator())
          : _errorMessage != null
              ? Center(child: Text('Erro: $_errorMessage'))
              : _orderDetails == null
                  ? const Center(child: Text('Detalhes não encontrados.'))
                  : _buildDetailsView(_orderDetails!),
    );
  }

  Widget _buildDetailsView(OrderDetailsDto details) {
    final formatter = DateFormat('dd/MM/yyyy HH:mm');
    final currencyFormatter = NumberFormat.currency(locale: 'pt_PT', symbol: '€');

    return SingleChildScrollView(
      padding: const EdgeInsets.all(16.0),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            'Stand: ${details.standName}',
            style: const TextStyle(fontSize: 24, fontWeight: FontWeight.bold),
          ),
          const SizedBox(height: 8),
          Text('Código de Levantamento: ${details.pickupCode}', style: TextStyle(color: Colors.grey[700])),
          Text('Data: ${formatter.format(details.placedAt)}', style: TextStyle(color: Colors.grey[700])),
          const SizedBox(height: 16),
          
          Chip(
            label: Text(details.status, style: const TextStyle(color: Colors.white)),
            backgroundColor: details.status == 'ONGOING' ? Colors.blue : Colors.green,
          ),
          const Divider(height: 32),

          const Text('Items Pedidos', style: TextStyle(fontSize: 20, fontWeight: FontWeight.w600)),
          const SizedBox(height: 12),
          ...details.items.map((item) => ListTile(
                title: Text(item.productName ?? 'Produto'),
                trailing: Text(
                  '${item.quantity} x ${currencyFormatter.format(item.unitPrice)}',
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
                subtitle: Text('Total: ${currencyFormatter.format(item.lineTotal)}'),
              )).toList(),
          
          const Divider(height: 32, thickness: 2),

          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              const Text('TOTAL DA ENCOMENDA', style: TextStyle(fontSize: 22, fontWeight: FontWeight.bold)),
              Text(
                currencyFormatter.format(details.totalAmount),
                style: TextStyle(
                  fontSize: 24, 
                  fontWeight: FontWeight.bold, 
                  color: Theme.of(context).primaryColor
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}