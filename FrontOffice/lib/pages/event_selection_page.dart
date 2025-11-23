// Em: lib/pages/event_selection_page.dart

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:geolocator/geolocator.dart';
import 'package:frontoffice/models/event.dart';
import 'package:frontoffice/services/api_client.dart';
import 'package:frontoffice/providers/event_context.dart';
import 'package:frontoffice/providers/cart.dart';
import 'package:frontoffice/pages/stands_page.dart';
// ⬇️ Imports Adicionados ⬇️
import 'package:frontoffice/providers/auth_service.dart';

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

  // ⬇️ Métodos existentes (_loadEvents, _requestLocationAndSort, _sortEventsByDistance, _showError) ⬇️
  // ... (manter todo o código dos métodos _loadEvents, _requestLocationAndSort, _sortEventsByDistance, _showError) ...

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
      bool serviceEnabled = await Geolocator.isLocationServiceEnabled();
      if (!serviceEnabled) {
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
        _showError('Permissão de localização negada permanentemente.');
        return;
      }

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
      final distA = a.distanceFrom(
          _currentPosition!.latitude, _currentPosition!.longitude);
      final distB = b.distanceFrom(
          _currentPosition!.latitude, _currentPosition!.longitude);
      return distA.compareTo(distB);
    });
  }

  void _showError(String message) {
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(message), backgroundColor: Colors.red),
    );
  }
  // ⬆️ Fim dos métodos existentes ⬆️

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

  String _formatDistance(double meters) {
    if (meters < 1000) {
      return '${meters.round()}m';
    } else {
      return '${(meters / 1000).toStringAsFixed(1)}km';
    }
  }

  String _formatDate(DateTime date) {
    return '${date.day}/${date.month}/${date.year}';
  }

  @override
  Widget build(BuildContext context) {
    // ⬇️ Acede ao contexto do Evento e da Autenticação ⬇️
    final eventContext = context.watch<EventContext>();
    final authService = context.watch<AuthService>();

    final userName = authService.currentUser?.name ??
        authService.currentUser?.email ??
        'Cliente';
    final userType = authService.currentUser?.userType ?? 'Convidado';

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
          // ⬇️ Botão de Logout ⬇️
          IconButton(
            icon: const Icon(Icons.logout),
            onPressed: authService.logout,
            tooltip: 'Logout',
          ),
          // Botão de Localização
          IconButton(
            icon: Icon(
                _sortByDistance ? Icons.my_location : Icons.location_searching),
            onPressed: _requestLocationAndSort,
            tooltip: 'Eventos perto de mim',
          ),
        ],
      ),
      body: Column(
        // Estrutura vertical para separar a saudação da lista
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // ⬇️ MENSAGEM DE BOAS-VINDAS (Saudação) ⬇️
          Padding(
            padding: const EdgeInsets.all(16.0),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Olá, ${userName}!',
                  style: const TextStyle(
                      fontSize: 20, fontWeight: FontWeight.bold),
                ),
                Text(
                  'Perfil: ${userType}',
                  style: const TextStyle(fontSize: 14, color: Colors.grey),
                ),
                const SizedBox(height: 8),
                const Text(
                  'Selecione um evento para continuar:',
                  style: TextStyle(fontSize: 16, color: Colors.black87),
                ),
              ],
            ),
          ),
          const Divider(height: 1),

          // ⬇️ CONTEÚDO PRINCIPAL (Lista de Eventos) ⬇️
          Expanded(
            child: _isLoading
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
                                      style: const TextStyle(
                                          fontWeight: FontWeight.bold),
                                    ),
                                    subtitle: Column(
                                      crossAxisAlignment:
                                          CrossAxisAlignment.start,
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
                                    trailing:
                                        const Icon(Icons.arrow_forward_ios),
                                    onTap: () => _selectEvent(event),
                                  ),
                                );
                              },
                            ),
                          ),
          ),
        ],
      ),
    );
  }
}
