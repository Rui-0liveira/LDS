import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:geolocator/geolocator.dart';
import 'package:frontoffice/models/event.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/pages/stands_page.dart';

class EventSelectionPage extends StatefulWidget {
  final bool allowBackNavigation;

  const EventSelectionPage({
    super.key,
    this.allowBackNavigation = false,
  });

  @override
  State<EventSelectionPage> createState() => _EventSelectionPageState();
}

class _EventSelectionPageState extends State<EventSelectionPage> {
  final ApiClient _apiClient = ApiClient();
  List<Event> _events = [];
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

  Future<void> _loadEvents() async {
    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final events = await _apiClient.getEvents();
      final now = DateTime.now();
      
      // Filter only active events (happening now or in the future)
      final activeEvents = events.where((event) => event.endAt.isAfter(now)).toList();
      
      setState(() {
        _events = activeEvents;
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

  Future<void> _requestLocationAndSort() async {
    try {
      // Check if location services are enabled
      bool serviceEnabled = await Geolocator.isLocationServiceEnabled();
      if (!serviceEnabled) {
        _showError('Serviços de localização estão desativados.');
        return;
      }

      // Check location permissions
      LocationPermission permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
        if (permission == LocationPermission.denied) {
          _showError('Permissão de localização negada.');
          return;
        }
      }

      if (permission == LocationPermission.deniedForever) {
        _showError('Permissão de localização negada permanentemente.');
        return;
      }

      // Get current position
      final position = await Geolocator.getCurrentPosition(
        desiredAccuracy: LocationAccuracy.high,
      );

      setState(() {
        _currentPosition = position;
        _sortByDistance = true;
        _sortEventsByDistance();
      });

      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Eventos ordenados por proximidade')),
      );
    } catch (e) {
      _showError('Erro ao obter localização: $e');
    }
  }

  void _sortEventsByDistance() {
    if (_currentPosition == null) return;

    _filteredEvents.sort((a, b) {
      final distA = a.distanceFrom(_currentPosition!.latitude, _currentPosition!.longitude);
      final distB = b.distanceFrom(_currentPosition!.latitude, _currentPosition!.longitude);
      return distA.compareTo(distB);
    });
  }

  void _showError(String message) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(message), backgroundColor: Colors.red),
    );
  }

  Future<void> _selectEvent(Event event) async {
    final eventContext = Provider.of<EventContext>(context, listen: false);
    final cart = Provider.of<Cart>(context, listen: false);

    // Check if changing event and cart has items
    if (eventContext.hasSelectedEvent && 
        eventContext.selectedEvent?.id != event.id && 
        !cart.isEmpty) {
      
      // Show confirmation dialog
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
      
      // Clear cart when changing events
      cart.clear();
    }

    // Select the event
    await eventContext.selectEvent(event);

    if (mounted) {
      // Navigate to stands page
      Navigator.of(context).pushReplacement(
        MaterialPageRoute(
          builder: (context) => const StandsPage(),
        ),
      );
    }
  }

  String _formatDistance(double meters) {
    if (meters < 1000) {
      return '${meters.round()}m';
    } else {
      return '${(meters / 1000).toStringAsFixed(1)}km';
    }
  }

  @override
  Widget build(BuildContext context) {
    final eventContext = context.watch<EventContext>();

    return Scaffold(
      appBar: AppBar(
        title: const Text('Escolher Evento'),
        leading: widget.allowBackNavigation && eventContext.hasSelectedEvent
            ? IconButton(
                icon: const Icon(Icons.arrow_back),
                onPressed: () {
                  Navigator.of(context).pushReplacement(
                    MaterialPageRoute(
                      builder: (context) => const StandsPage(),
                    ),
                  );
                },
              )
            : null,
        actions: [
          IconButton(
            icon: Icon(_sortByDistance ? Icons.my_location : Icons.location_searching),
            onPressed: _requestLocationAndSort,
            tooltip: 'Eventos perto de mim',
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
                        onPressed: _loadEvents,
                        child: const Text('Tentar novamente'),
                      ),
                    ],
                  ),
                )
              : _filteredEvents.isEmpty
                  ? const Center(
                      child: Text('Nenhum evento ativo disponível'),
                    )
                  : RefreshIndicator(
                      onRefresh: _loadEvents,
                      child: ListView.builder(
                        itemCount: _filteredEvents.length,
                        itemBuilder: (context, index) {
                          final event = _filteredEvents[index];
                          final distance = _currentPosition != null
                              ? event.distanceFrom(
                                  _currentPosition!.latitude,
                                  _currentPosition!.longitude,
                                )
                              : null;

                          return Card(
                            margin: const EdgeInsets.symmetric(
                              horizontal: 16,
                              vertical: 8,
                            ),
                            child: ListTile(
                              title: Text(
                                event.name,
                                style: const TextStyle(fontWeight: FontWeight.bold),
                              ),
                              subtitle: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(event.venueName),
                                  Text(
                                    '${_formatDate(event.startAt)} - ${_formatDate(event.endAt)}',
                                    style: TextStyle(
                                      fontSize: 12,
                                      color: Colors.grey[600],
                                    ),
                                  ),
                                  if (distance != null)
                                    Text(
                                      'Distância: ${_formatDistance(distance)}',
                                      style: TextStyle(
                                        fontSize: 12,
                                        color: Colors.blue[700],
                                        fontWeight: FontWeight.w500,
                                      ),
                                    ),
                                ],
                              ),
                              trailing: const Icon(Icons.arrow_forward_ios),
                              onTap: () => _selectEvent(event),
                            ),
                          );
                        },
                      ),
                    ),
    );
  }

  String _formatDate(DateTime date) {
    return '${date.day}/${date.month}/${date.year}';
  }
}
