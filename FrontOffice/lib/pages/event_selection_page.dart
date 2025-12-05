import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:geolocator/geolocator.dart';
import 'package:frontoffice/models/event.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/pages/stands_page.dart';
import 'package:frontoffice/providers/auth_service.dart';
import 'package:frontoffice/widgets/main_bottom_nav.dart';
import 'package:frontoffice/pages/my_orders_page.dart';

/// Lets the user pick an active event before browsing stands.
class EventSelectionPage extends StatefulWidget {
  final bool allowBackNavigation;

  const EventSelectionPage({
    super.key,
    this.allowBackNavigation = false,
  });

  @override
  State<EventSelectionPage> createState() => _EventSelectionPageState();
}

/// Manages the event list, filtering, and proximity sorting.
class _EventSelectionPageState extends State<EventSelectionPage> {
  final ApiClient _apiClient = ApiClient();
  List<Event> _filteredEvents = [];
  bool _isLoading = true;
  String? _errorMessage;
  Position? _currentPosition;
  bool _sortByDistance = false;

  @override
  void initState() {
    super.initState();
    _loadEvents();
  }

  /// Fetches events from the API and keeps only currently active ones.
  Future<void> _loadEvents() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final events = await _apiClient.getEvents();
      final now = DateTime.now();

      final activeEvents =
          events.where((event) => event.endAt.isAfter(now)).toList();

      setState(() {
        _filteredEvents = activeEvents;
        _isLoading = false;
      });
    } catch (e) {
      setState(() {
        _errorMessage = 'Erro ao carregar eventos: $e';
        _isLoading = false;
      });
    }
  }

  /// Requests location permission and sorts events by distance.
  Future<void> _requestLocationAndSort() async {
    try {
      bool serviceEnabled = await Geolocator.isLocationServiceEnabled();
      if (!serviceEnabled) {
        if (!mounted) return;
        _showError('Serviços de localização estão desativados.');
        return;
      }

      LocationPermission permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
        if (permission == LocationPermission.denied) {
          _showError('Permissão de localização negada.');
          return;
        }
      }

      if (permission == LocationPermission.deniedForever) {
        if (!mounted) return;
        _showError('Permissão de localização negada permanentemente.');
        return;
      }

      final position = await Geolocator.getCurrentPosition(
        desiredAccuracy: LocationAccuracy.high,
      );
      if (!mounted) return;

      setState(() {
        _currentPosition = position;
        _sortByDistance = true;
        _sortEventsByDistance();
      });

      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Eventos ordenados por proximidade')),
      );
    } catch (e) {
      if (!mounted) return;
      _showError('Erro ao obter localização: $e');
    }
  }

  /// Applies an in-place sort using the latest user position.
  void _sortEventsByDistance() {
    if (_currentPosition == null) return;

    _filteredEvents.sort((a, b) {
      final distA = a.distanceFrom(
          _currentPosition!.latitude, _currentPosition!.longitude);
      final distB = b.distanceFrom(
          _currentPosition!.latitude, _currentPosition!.longitude);
      return distA.compareTo(distB);
    });
  }

  /// Shows an error via `SnackBar`, preserving the current page.
  void _showError(String message) {
    if (!mounted) return;

    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(message), backgroundColor: Colors.red),
    );
  }

  /// Persists the selected event and transitions to the stands list.
  Future<void> _selectEvent(Event event) async {
    final eventContext = Provider.of<EventContext>(context, listen: false);
    final cart = Provider.of<Cart>(context, listen: false);

    if (eventContext.hasSelectedEvent &&
        eventContext.selectedEvent?.id != event.id &&
        !cart.isEmpty) {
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

    await eventContext.selectEvent(event);

    if (mounted) {
      Navigator.of(context).pushReplacement(
        MaterialPageRoute(
          builder: (context) => const StandsPage(),
        ),
      );
    }
  }

  /// Formats meters into a short, human-friendly string.
  String _formatDistance(double meters) {
    if (meters < 1000) {
      return '${meters.round()}m';
    } else {
      return '${(meters / 1000).toStringAsFixed(1)}km';
    }
  }

  /// Formats the date using a simple dd/mm/yyyy pattern.
  String _formatDate(DateTime date) {
    return '${date.day}/${date.month}/${date.year}';
  }

  @override
  Widget build(BuildContext context) {
    final eventContext = context.watch<EventContext>();
    final authService = context.watch<AuthService>();

    final userName = authService.currentUser?.name ??
        authService.currentUser?.email ??
        'Cliente';
    final userType = authService.currentUser?.userType ?? 'Convidado';

    return Scaffold(
      backgroundColor: Colors.white,
      body: SafeArea(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Padding(
              padding:
                  const EdgeInsets.symmetric(horizontal: 24, vertical: 18),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  if (widget.allowBackNavigation &&
                      eventContext.hasSelectedEvent)
                    IconButton(
                      icon: const Icon(Icons.arrow_back_ios_new_rounded),
                      onPressed: () {
                        Navigator.of(context).pushReplacement(
                          MaterialPageRoute(
                            builder: (context) => const StandsPage(),
                          ),
                        );
                      },
                    ),
                  if (widget.allowBackNavigation &&
                      eventContext.hasSelectedEvent)
                    const SizedBox(width: 8),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Lista de eventos',
                          style: TextStyle(
                            fontSize: 26,
                            fontWeight: FontWeight.w600,
                            color: Colors.grey.shade800,
                          ),
                        ),
                        const SizedBox(height: 4),
                        Text(
                          'Olá, $userName · $userType',
                          style: const TextStyle(
                            fontSize: 14,
                            color: Color(0xFF8E8A9E),
                          ),
                        ),
                        const SizedBox(height: 8),
                        const Text(
                          'Escolha um evento para continuar',
                          style: TextStyle(
                            fontSize: 15,
                            color: Color(0xFF5C5A65),
                          ),
                        ),
                      ],
                    ),
                  ),
                  Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      IconButton(
                        icon: Icon(
                          _sortByDistance
                              ? Icons.my_location
                              : Icons.location_searching,
                        ),
                        color: const Color(0xFF5E4B9B),
                        tooltip: 'Eventos perto de mim',
                        onPressed: _requestLocationAndSort,
                      ),
                      IconButton(
                        icon: const Icon(Icons.logout),
                        color: const Color(0xFFB3261E),
                        tooltip: 'Terminar sessão',
                        onPressed: () => _logout(authService),
                      ),
                    ],
                  ),
                ],
              ),
            ),
            Expanded(child: _buildEventBody()),
            Padding(
              padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
              child: SizedBox(
                width: double.infinity,
                child: ElevatedButton(
                  onPressed: () {
                    ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(
                        content:
                            Text('Reportar problema ainda não disponível.'),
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

  /// Chooses between loading, error, empty or list layouts.
  Widget _buildEventBody() {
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
              onPressed: _loadEvents,
              child: const Text('Tentar novamente'),
            ),
          ],
        ),
      );
    }

    if (_filteredEvents.isEmpty) {
      return const Center(child: Text('Nenhum evento ativo disponível'));
    }

    return RefreshIndicator(
      onRefresh: _loadEvents,
      child: ListView.separated(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
        itemCount: _filteredEvents.length,
        separatorBuilder: (_, __) => const SizedBox(height: 12),
        itemBuilder: (context, index) {
          final event = _filteredEvents[index];
          final distance = _currentPosition != null
              ? event.distanceFrom(
                  _currentPosition!.latitude,
                  _currentPosition!.longitude,
                )
              : null;
          return _buildEventCard(event, distance);
        },
      ),
    );
  }

  /// Renders a single event card, optionally showing distance badges.
  Widget _buildEventCard(Event event, double? distance) {
    return GestureDetector(
      onTap: () => _selectEvent(event),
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
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(
                  child: Text(
                    event.name,
                    style: const TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.w600,
                    ),
                  ),
                ),
                if (distance != null)
                  Text(
                    _formatDistance(distance),
                    style: const TextStyle(
                      fontSize: 13,
                      color: Color(0xFF5E4B9B),
                      fontWeight: FontWeight.w600,
                    ),
                  ),
              ],
            ),
            const SizedBox(height: 8),
            Text(
              event.venueName,
              style: const TextStyle(
                color: Color(0xFF7A7691),
              ),
            ),
            const SizedBox(height: 12),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                _InfoBadge(
                  label: 'Inicio',
                  value: _formatDate(event.startAt),
                ),
                _InfoBadge(
                  label: 'Fim',
                  value: _formatDate(event.endAt),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  /// Handles taps on the bottom navigation bar.
  void _handleNavigation(MainBottomNavItem item) {
    if (item == MainBottomNavItem.home) return;

    if (item == MainBottomNavItem.account) {
      Navigator.of(context).push(
        MaterialPageRoute(builder: (_) => const MyOrdersPage()),
      );
    } else if (item == MainBottomNavItem.map) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Mapa ainda não disponível.')),
      );
    }
  }

  /// Clears auth state and returns to the first route.
  Future<void> _logout(AuthService authService) async {
    await authService.logout();
    if (mounted) {
      Navigator.of(context).popUntil((route) => route.isFirst);
    }
  }
}

/// Small helper widget for displaying date/time metadata.
class _InfoBadge extends StatelessWidget {
  final String label;
  final String value;

  const _InfoBadge({required this.label, required this.value});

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
