// Em: lib/pages/stand_menu_page.dart

import 'package:flutter/material.dart';
import 'package:frontoffice/models/product.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/pages/stand_feed_page.dart';

// 1. O Widget Principal (Stateless, para aceitar os parâmetros)
class StandMenuPage extends StatefulWidget {
  final String standId;
  final String standName;

  const StandMenuPage({
    super.key,
    required this.standId,
    required this.standName,
  });

  @override
  State<StandMenuPage> createState() => _StandMenuPageState();
}

// 2. O State (Para gerenciar a chamada à API)
class _StandMenuPageState extends State<StandMenuPage> with SingleTickerProviderStateMixin {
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

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.standName),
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
                      ? const Center(child: Text('Nenhum item de menu disponível.'))
                      : ListView.builder(
                          itemCount: _menuItems.length,
                          itemBuilder: (context, index) {
                            final product = _menuItems[index];
                            return ListTile(
                              title: Text(product.name),
                              subtitle: Text(product.description),
                              trailing: Text('€${product.price.toStringAsFixed(2)}'),
                              enabled: product.isActive,
                            );
                          },
                        ),
          // Feed tab
          StandFeedPage(standId: widget.standId),
        ],
      ),
    );
  }
}