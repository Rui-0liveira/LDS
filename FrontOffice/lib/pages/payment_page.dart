import 'package:flutter/material.dart';
import 'dart:convert';
import 'package:http/http.dart' as http;
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/widgets/error_dialog.dart';

/// Simulates a card payment form and notifies the backend via callback.
class PaymentPage extends StatefulWidget {
  final String orderId;
  final double totalAmount;
  final String authToken;

  const PaymentPage({
    Key? key,
    required this.orderId,
    required this.totalAmount,
    required this.authToken,
  }) : super(key: key);

  @override
  State<PaymentPage> createState() => _PaymentPageState();
}

/// Manages payment intent creation and confirmation UX.
class _PaymentPageState extends State<PaymentPage> {
  bool _isLoading = true;
  String? _errorMessage;
  String? _clientSecret;
  String? _stripePaymentIntentId;
  bool _paymentProcessing = false;

  @override
  void initState() {
    super.initState();
    _initializePayment();
  }

  /// Requests a payment intent and initialises Stripe.
  Future<void> _initializePayment() async {
    try {
      final response = await http.post(
        Uri.parse('${ApiClient.baseUrl}/orders/${widget.orderId}/pay'),
        headers: {
          'Content-Type': 'application/json',
          'Authorization': 'Bearer ${widget.authToken}',
        },
        body: json.encode({'totalAmount': widget.totalAmount}),
      );

      if (response.statusCode == 200) {
        final data = json.decode(response.body);
        _clientSecret = data['clientSecret'];
        _stripePaymentIntentId = _clientSecret!.split('_secret_')[0];

        setState(() {
          _isLoading = false;
        });

        _injectStripeScript();
      } else {
        final message =
            'Erro ao inicializar pagamento: ${response.statusCode}';
        if (!mounted) return;
        setState(() {
          _isLoading = false;
          _errorMessage = message;
        });
        await ErrorDialog.show(context, message, title: 'Pagamento');
      }
    } catch (e) {
      if (!mounted) return;
      final message = 'Erro: $e';
      setState(() {
        _isLoading = false;
        _errorMessage = message;
      });
      await ErrorDialog.show(context, message, title: 'Pagamento');
    }
  }

  /// Injects Stripe.js when running on the web (currently stubbed).
  void _injectStripeScript() {
    // Inject Stripe.js script
    //js.context.callMethod('eval', [
    //  '''
    //  if (!document.getElementById('stripe-js')) {
    //    var script = document.createElement('script');
    //    script.id = 'stripe-js';
    //    script.src = 'https://js.stripe.com/v3/';
    //    document.head.appendChild(script);
    //  }
    //'''
    //]);
  }

  /// Validates state and triggers the mock payment confirmation flow.
  Future<void> _processPayment() async {
    if (_paymentProcessing) return;

    setState(() {
      _paymentProcessing = true;
    });

    try {
      final result = await _confirmCardPayment();

      if (result == 'success') {
        await _handlePaymentSuccess();
      } else {
        if (!mounted) return;
        setState(() {
          _errorMessage = result;
          _paymentProcessing = false;
        });
        await ErrorDialog.show(context, result, title: 'Pagamento');
      }
    } catch (e) {
      if (!mounted) return;
      final message = 'Erro ao processar pagamento: $e';
      setState(() {
        _errorMessage = message;
        _paymentProcessing = false;
      });
      await ErrorDialog.show(context, message, title: 'Pagamento');
    }
  }

  /// Temporary mocked confirmation to unblock UI tests.
  Future<String> _confirmCardPayment() async {
    // Only simulated successful payment
    await Future.delayed(const Duration(seconds: 2));
    return 'success';
  }

  /// Notifies the API that Stripe confirmed the payment.
  Future<void> _handlePaymentSuccess() async {
    try {
      final response = await http.post(
        Uri.parse(
            '${ApiClient.baseUrl}/orders/${widget.orderId}/payment-callback'),
        headers: {
          'Content-Type': 'application/json',
          'Authorization': 'Bearer ${widget.authToken}',
        },
        body: json.encode({'stripePaymentIntentId': _stripePaymentIntentId}),
      );

      if (response.statusCode == 200) {
        if (mounted) {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              content: Text('Pagamento realizado com sucesso!'),
              backgroundColor: Colors.green,
              duration: Duration(seconds: 2),
            ),
          );
          Navigator.of(context).pop(true);
        }
      } else {
        throw Exception('Falha ao confirmar pagamento: ${response.statusCode}');
      }
    } catch (e) {
      if (!mounted) return;
      final message = 'Erro ao confirmar pagamento: $e';
      setState(() {
        _errorMessage = message;
        _paymentProcessing = false;
      });
      await ErrorDialog.show(context, message, title: 'Pagamento');
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Pagamento'),
        backgroundColor: Colors.blue,
      ),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator())
          : _errorMessage != null
              ? Center(
                  child: Padding(
                    padding: const EdgeInsets.all(16.0),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        const Icon(Icons.error_outline,
                            size: 64, color: Colors.red),
                        const SizedBox(height: 16),
                        Text(
                          _errorMessage!,
                          style: const TextStyle(fontSize: 16),
                          textAlign: TextAlign.center,
                        ),
                        const SizedBox(height: 24),
                        ElevatedButton(
                          onPressed: () => Navigator.of(context).pop(),
                          child: const Text('Voltar'),
                        ),
                      ],
                    ),
                  ),
                )
              : SingleChildScrollView(
                  child: Padding(
                    padding: const EdgeInsets.all(24.0),
                    child: Center(
                      child: Card(
                        elevation: 4,
                        child: Container(
                          constraints: const BoxConstraints(maxWidth: 500),
                          padding: const EdgeInsets.all(32.0),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              const Icon(
                                Icons.payment,
                                size: 64,
                                color: Colors.blue,
                              ),
                              const SizedBox(height: 24),
                              const Text(
                                'Resumo do Pagamento',
                                style: TextStyle(
                                  fontSize: 24,
                                  fontWeight: FontWeight.bold,
                                ),
                                textAlign: TextAlign.center,
                              ),
                              const SizedBox(height: 24),
                              Container(
                                padding: const EdgeInsets.all(16),
                                decoration: BoxDecoration(
                                  color: Colors.grey[100],
                                  borderRadius: BorderRadius.circular(8),
                                ),
                                child: Column(
                                  children: [
                                    Row(
                                      mainAxisAlignment:
                                          MainAxisAlignment.spaceBetween,
                                      children: [
                                        const Text(
                                          'Order ID:',
                                          style: TextStyle(
                                              fontSize: 14, color: Colors.grey),
                                        ),
                                        Text(
                                          widget.orderId.substring(0, 8) +
                                              '...',
                                          style: const TextStyle(fontSize: 14),
                                        ),
                                      ],
                                    ),
                                    const Divider(height: 24),
                                    Row(
                                      mainAxisAlignment:
                                          MainAxisAlignment.spaceBetween,
                                      children: [
                                        const Text(
                                          'Total:',
                                          style: TextStyle(
                                            fontSize: 20,
                                            fontWeight: FontWeight.bold,
                                          ),
                                        ),
                                        Text(
                                          '€${widget.totalAmount.toStringAsFixed(2)}',
                                          style: const TextStyle(
                                            fontSize: 24,
                                            fontWeight: FontWeight.bold,
                                            color: Colors.blue,
                                          ),
                                        ),
                                      ],
                                    ),
                                  ],
                                ),
                              ),
                              const SizedBox(height: 32),
                              const Text(
                                'Informação do Cartão',
                                style: TextStyle(
                                  fontSize: 16,
                                  fontWeight: FontWeight.w500,
                                ),
                              ),
                              const SizedBox(height: 16),
                              TextField(
                                decoration: InputDecoration(
                                  labelText: 'Número do Cartão',
                                  hintText: '4242 4242 4242 4242',
                                  border: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(8),
                                  ),
                                  prefixIcon: const Icon(Icons.credit_card),
                                ),
                                keyboardType: TextInputType.number,
                              ),
                              const SizedBox(height: 16),
                              Row(
                                children: [
                                  Expanded(
                                    child: TextField(
                                      decoration: InputDecoration(
                                        labelText: 'Validade',
                                        hintText: 'MM/AA',
                                        border: OutlineInputBorder(
                                          borderRadius:
                                              BorderRadius.circular(8),
                                        ),
                                      ),
                                      keyboardType: TextInputType.datetime,
                                    ),
                                  ),
                                  const SizedBox(width: 16),
                                  Expanded(
                                    child: TextField(
                                      decoration: InputDecoration(
                                        labelText: 'CVV',
                                        hintText: '123',
                                        border: OutlineInputBorder(
                                          borderRadius:
                                              BorderRadius.circular(8),
                                        ),
                                      ),
                                      keyboardType: TextInputType.number,
                                      obscureText: true,
                                    ),
                                  ),
                                ],
                              ),
                              const SizedBox(height: 32),
                              ElevatedButton(
                                onPressed:
                                    _paymentProcessing ? null : _processPayment,
                                style: ElevatedButton.styleFrom(
                                  padding:
                                      const EdgeInsets.symmetric(vertical: 16),
                                  backgroundColor: Colors.blue,
                                  shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(8),
                                  ),
                                ),
                                child: _paymentProcessing
                                    ? const SizedBox(
                                        height: 20,
                                        width: 20,
                                        child: CircularProgressIndicator(
                                          color: Colors.white,
                                          strokeWidth: 2,
                                        ),
                                      )
                                    : Text(
                                        'Pagar €${widget.totalAmount.toStringAsFixed(2)}',
                                        style: const TextStyle(
                                          fontSize: 18,
                                          fontWeight: FontWeight.bold,
                                          color: Colors.white,
                                        ),
                                      ),
                              ),
                              const SizedBox(height: 16),
                              const Text(
                                '🔒 Pagamento seguro processado via Stripe',
                                style: TextStyle(
                                  fontSize: 12,
                                  color: Colors.grey,
                                ),
                                textAlign: TextAlign.center,
                              ),
                            ],
                          ),
                        ),
                      ),
                    ),
                  ),
                ),
    );
  }
}
