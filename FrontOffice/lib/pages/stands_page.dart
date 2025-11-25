import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/models/stand.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/pages/cart_page.dart';
import 'package:frontoffice/pages/stand_menu_page.dart'; // Import necessário
import 'package:frontoffice/pages/cart_page.dart';

class StandsPage extends StatefulWidget {
  const StandsPage({super.key});

  @override
  State<StandsPage> createState() => _StandsPageState();
}

class _StandsPageState extends State<StandsPage> {
  final ApiClient _apiClient = ApiClient();
  List<Stand> _stands = [];
  bool _isLoading = true;
  String? _errorMessage;

  @override
  void initState() {
    super.initState();
    _loadStands();
  }

  Future<void> _loadStands() async {
    final eventContext = Provider.of<EventContext>(context, listen: false);

    if (!eventContext.hasSelectedEvent) {
      // Se por algum motivo o evento for perdido, redireciona para a seleção.
      WidgetsBinding.instance.addPostFrameCallback((_) {
        Navigator.of(context).pushReplacement(
          MaterialPageRoute(
            builder: (context) => const EventSelectionPage(),
          ),
        );
      });
        actions: [
          Padding(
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
      });
    }
  }

  void _changeEvent() async {
    final cart = Provider.of<Cart>(context, listen: false);

    if (!cart.isEmpty) {
      final shouldChange = await showDialog<bool>(
        context: context,
        builder: (context) => AlertDialog(
          title: const Text('Mudar de evento?'),
          content: const Text(
            'Ao mudar de evento, o carrinho atual será limpo. Deseja continuar?',
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.of(context).pop(false),
              child: const Text('Cancelar'),
            ),
            TextButton(
              onPressed: () => Navigator.of(context).pop(true),
              child: const Text('Confirmar'),
            ),
          ],
        ),
      );

      if (shouldChange != true) return;

      cart.clear();
    }

    if (mounted) {
      // ⬇️ Usa PUSH para adicionar a EventSelectionPage ao topo da pilha ⬇️
      Navigator.of(context)
          .push(
            MaterialPageRoute(
              builder: (context) =>
                  const EventSelectionPage(allowBackNavigation: true),
            ),
          )
          .then((_) =>
              _loadStands()); // Recarrega os stands se a seleção de evento for alterada
    }
  }

  @override
  Widget build(BuildContext context) {
    final eventContext = Provider.of<EventContext>(context);
    final cart = Provider.of<Cart>(context);

    return Scaffold(
      appBar: AppBar(
        // ⬇️ CORREÇÃO: leading usa POP para voltar para a página anterior (HomePage) ⬇️
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            Navigator.of(context).pop();
          },
          tooltip: 'Voltar',
        ),
        title: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text('Stands', style: TextStyle(fontSize: 18)),
            if (eventContext.hasSelectedEvent)
              Text(
                eventContext.selectedEvent!.name,
                style: const TextStyle(
                    fontSize: 12, fontWeight: FontWeight.normal),
              ),
          ],
        ),
        actions: [
          if (cart.itemCount > 0)
            Padding(
              padding: const EdgeInsets.only(right: 8.0),
              child: Center(
                child: Badge(
                  label: Text('${cart.itemCount}'),
                  child: IconButton(
                    icon: const Icon(Icons.shopping_cart),
                    onPressed: () {
                      Navigator.of(context).push(
                        MaterialPageRoute(builder: (_) => const CartPage()),
                      );
                    },
                  ),
                ),
              ),
            ),
          IconButton(
            icon: const Icon(Icons.event),
            onPressed:
                _changeEvent, // Chama a função que faz PUSH para EventSelectionPage
            tooltip: 'Mudar evento',
          ),
        ],
      ),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator())
          : _errorMessage != null
              ? Center(
                  child: Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      Text(_errorMessage!, textAlign: TextAlign.center),
                      const SizedBox(height: 16),
                      ElevatedButton(
                        onPressed: _loadStands,
                        child: const Text('Tentar novamente'),
                      ),
                    ],
                  ),
                )
              : _stands.isEmpty
                  ? Center(
                      child: Column(
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          const Text('Nenhum stand disponível neste evento'),
                          const SizedBox(height: 16),
                          ElevatedButton(
                            onPressed: _changeEvent,
                            child: const Text('Escolher outro evento'),
                          ),
                        ],
                      ),
                    )
                  : RefreshIndicator(
                      onRefresh: _loadStands,
                      child: ListView.builder(
                        itemCount: _stands.length,
                        itemBuilder: (context, index) {
                          final stand = _stands[index];

                          return Card(
                            margin: const EdgeInsets.symmetric(
                                horizontal: 16, vertical: 8),
                            child: ListTile(
                              leading: Icon(
                                stand.isOpen
                                    ? Icons.store
                                    : Icons.store_mall_directory,
                                color:
                                    stand.isOpen ? Colors.green : Colors.grey,
                                size: 40,
                              ),
                              title: Text(
                                stand.name,
                                style: const TextStyle(
                                    fontWeight: FontWeight.bold),
                              ),
                              subtitle: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text('Tipo: ${stand.type}'),
                                  Row(
                                    children: [
                                      Icon(
                                        stand.isOpen
                                            ? Icons.check_circle
                                            : Icons.cancel,
                                        size: 14,
                                        color: stand.isOpen
                                            ? Colors.green
                                            : Colors.red,
                                      ),
                                      const SizedBox(width: 4),
                                      Text(
                                        stand.isOpen ? 'Aberto' : 'Fechado',
                                        style: TextStyle(
                                          color: stand.isOpen
                                              ? Colors.green
                                              : Colors.red,
                                          fontWeight: FontWeight.w500,
                                        ),
                                      ),
                                    ],
                                  ),
                                ],
                              ),
                              trailing: const Icon(Icons.arrow_forward_ios),
                              onTap: () {
                                // ⬇️ Navegação para o Menu ⬇️
                                Navigator.of(context).push(
                                  MaterialPageRoute(
                                    builder: (context) => StandMenuPage(
                                      standId: stand.id,
                                      standName: stand.name,
                                      isStandOpen: stand.isOpen,
                                    ),
                                  ),
                                );
                              },
                            ),
                          );
                        },
                      ),
                    ),
    );
  }

  void _openCart() {
    Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => const CartPage()),
    );
  }
}
