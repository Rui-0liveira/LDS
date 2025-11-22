// Em: lib/pages/order_detail_page.dart

import 'package:flutter/material.dart';

class OrderDetailPage extends StatelessWidget {
  final String orderId;

  const OrderDetailPage({super.key, required this.orderId});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Detalhes da Encomenda'),
      ),
      body: Center(
        child: Text('A visualizar detalhes da encomenda ID: $orderId'),
      ),
    );
  }
}