import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:frontoffice/models/stand.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/pages/event_selection_page.dart';
import 'package:frontoffice/pages/cart_page.dart';
import 'package:frontoffice/pages/stand_menu_page.dart';
import 'package:frontoffice/pages/my_orders_page.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/widgets/main_bottom_nav.dart';

/// Displays the list of stands for the currently selected event.
class StandsPage extends StatefulWidget {
  const StandsPage({super.key});

  @override
  State<StandsPage> createState() => _StandsPageState();
}

/// Loads stand data and manages navigation to menu/cart pages.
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

  /// Fetches stands for the selected event, redirecting if none selected.
  Future<void> _loadStands() async {
    final eventContext = Provider.of<EventContext>(context, listen: false);

    if (!eventContext.hasSelectedEvent) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        Navigator.of(context).pushReplacement(
          MaterialPageRoute(
            builder: (context) => const EventSelectionPage(),
          ),
        );
      });
      return;
    }

    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final eventId = eventContext.selectedEvent!.id;
      final stands = await _apiClient.getStandsByEventId(eventId);

      if (!mounted) return;
      setState(() {
        _stands = stands;
        _isLoading = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _errorMessage = 'Erro ao carregar stands: $e';
        _isLoading = false;
      });
    }
  }

  /// Prompts the user to clear the cart before switching events.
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
      Navigator.of(context)
          .push(
            MaterialPageRoute(
              builder: (context) =>
                  const EventSelectionPage(allowBackNavigation: true),
            ),
          )
          .then((_) =>
              _loadStands());
    }
  }

  @override
  Widget build(BuildContext context) {
    final eventContext = context.watch<EventContext>();
    final cart = context.watch<Cart>();
    final authService = context.read<AuthService>();

    return Scaffold(
      backgroundColor: Colors.white,
      body: SafeArea(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 18),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Lista de barracas',
                          style: TextStyle(
                            fontSize: 26,
                            fontWeight: FontWeight.w600,
                            color: Colors.grey.shade800,
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          eventContext.selectedEvent?.name ?? 'Nenhum evento selecionado',
                          style: const TextStyle(
                            fontSize: 14,
                            color: Color(0xFF8E8A9E),
                          ),
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(width: 12),
                  Column(
                    crossAxisAlignment: CrossAxisAlignment.end,
                    children: [
                      Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          IconButton(
                            icon: const Icon(Icons.logout),
                            tooltip: 'Terminar sessão',
                            color: const Color(0xFFB3261E),
                            onPressed: () => _logout(authService),
                          ),
                          Badge(
                            isLabelVisible: cart.itemCount > 0,
                            label: Text('${cart.itemCount}'),
                            child: IconButton(
                              icon: const Icon(Icons.shopping_bag_outlined),
                              tooltip: 'Ver carrinho',
                              onPressed: _openCart,
                            ),
                          ),
                        ],
                      ),
                      TextButton.icon(
                        onPressed: _changeEvent,
                        icon: const Icon(Icons.event_repeat, size: 16),
                        style: TextButton.styleFrom(
                          foregroundColor: const Color(0xFF5E4B9B),
                          padding: EdgeInsets.zero,
                        ),
                        label: const Text('Trocar evento'),
                      ),
                    ],
                  ),
                ],
              ),
            ),
            Expanded(child: _buildBody()),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
              child: SizedBox(
                width: double.infinity,
                child: ElevatedButton(
                  onPressed: () {
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(
                        content: Text('Reportar problema ainda não disponível.'),
                      ),
                    );
                  },
                  style: ElevatedButton.styleFrom(
                    backgroundColor: Colors.black,
                    foregroundColor: Colors.white,
                    padding: const EdgeInsets.symmetric(vertical: 14),
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(12),
                    ),
                  ),
                  child: const Text('Reportar Problema'),
                ),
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

  /// Builds the main list body with loading/error/empty states.
  Widget _buildBody() {
    if (_isLoading) {
      return const Center(child: CircularProgressIndicator());
    }

    if (_errorMessage != null) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24),
              child: Text(
                _errorMessage!,
                textAlign: TextAlign.center,
              ),
            ),
            const SizedBox(height: 16),
            ElevatedButton(
              onPressed: _loadStands,
              child: const Text('Tentar novamente'),
            ),
          ],
        ),
      );
    }

    if (_stands.isEmpty) {
      return Center(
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
      );
    }

    return RefreshIndicator(
      onRefresh: _loadStands,
      child: ListView.separated(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
        itemCount: _stands.length,
        separatorBuilder: (_, __) => const SizedBox(height: 12),
        itemBuilder: (context, index) => _buildStandCard(_stands[index]),
      ),
    );
  }

  /// Card UI that summarises a stand and navigates into its menu.
  Widget _buildStandCard(Stand stand) {
    final waitTime = stand.averageDeliveryTime != null
        ? '${stand.averageDeliveryTime!.round()} min'
        : 'Sem tempo';
    final ratingText = stand.grade != null
        ? '${stand.grade!.toStringAsFixed(1)}☆'
        : 'Sem avaliação';
    final typeLabel = _translateStandType(stand.type);
    final statusColor = stand.isOpen ? const Color(0xFF2E7D32) : const Color(0xFFD32F2F);

    return GestureDetector(
      onTap: () {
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
      child: Container(
        padding: const EdgeInsets.all(18),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(18),
          border: Border.all(color: const Color(0xFFE2DCEC)),
          boxShadow: const [
            BoxShadow(
              color: Color(0x11000000),
              blurRadius: 12,
              offset: Offset(0, 4),
            ),
          ],
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        stand.name,
                        style: const TextStyle(
                          fontSize: 18,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                      const SizedBox(height: 6),
                      Row(
                        children: [
                          Icon(
                            stand.isOpen ? Icons.circle : Icons.stop_circle,
                            color: statusColor,
                            size: 12,
                          ),
                          const SizedBox(width: 6),
                          Text(
                            stand.isOpen ? 'Aberto' : 'Fechado',
                            style: TextStyle(
                              color: statusColor,
                              fontWeight: FontWeight.w500,
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
                Column(
                  crossAxisAlignment: CrossAxisAlignment.end,
                  children: [
                    Text(
                      typeLabel,
                      style: const TextStyle(
                        fontWeight: FontWeight.w500,
                        color: Color(0xFF7A7691),
                      ),
                    ),
                    const SizedBox(height: 6),
                    const Icon(Icons.arrow_forward_ios, size: 16, color: Color(0xFFB5B1C7)),
                  ],
                ),
              ],
            ),
            const SizedBox(height: 16),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                _InfoBlock(label: 'Classificação', value: ratingText),
                _InfoBlock(label: 'Tempo médio', value: waitTime),
              ],
            ),
          ],
        ),
      ),
    );
  }

  /// Converts backend stand type codes to human-readable labels.
  String _translateStandType(String type) {
    switch (type.toUpperCase()) {
      case 'FOOD_TRUCK':
      case 'COMIDA':
        return 'Comida';
      case 'DRINKING_STAND':
      case 'BEBIDA':
        return 'Bebida';
      default:
        return 'Outro';
    }
  }

  /// Handles taps on the persistent navigation bar.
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

  /// Clears the stack and takes the user back to event selection.
  void _navigateToEventList() {
    Navigator.of(context).pushAndRemoveUntil(
      MaterialPageRoute(builder: (_) => const EventSelectionPage()),
      (route) => false,
    );
  }

  /// Pushes the cart page so users can review their items.
  void _openCart() {
    Navigator.of(context).push(
      MaterialPageRoute(builder: (_) => const CartPage()),
    );
  }

  /// Logs out the user and returns to the first route.
  Future<void> _logout(AuthService authService) async {
    await authService.logout();
    if (mounted) {
      Navigator.of(context).popUntil((route) => route.isFirst);
    }
  }
}

/// Helper widget for displaying key/value metadata inside cards.
class _InfoBlock extends StatelessWidget {
  final String label;
  final String value;

  const _InfoBlock({required this.label, required this.value});

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          label,
          style: const TextStyle(
            fontSize: 12,
            color: Color(0xFF9D95B3),
          ),
        ),
        const SizedBox(height: 4),
        Text(
          value,
          style: const TextStyle(
            fontSize: 16,
            fontWeight: FontWeight.w600,
          ),
        ),
      ],
    );
  }
}
