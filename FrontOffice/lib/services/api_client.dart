import 'dart:convert';
import 'package:http/http.dart' as http;
import 'package:frontoffice/models/event.dart';
import 'package:frontoffice/models/stand.dart';
import 'package:frontoffice/models/product.dart';

class ApiClient {
  // TODO: Configurar baseUrl conforme ambiente (dev/prod)
  static const String baseUrl = 'http://localhost:5000/api';

  /// Fetch all active events
  Future<List<Event>> getEvents() async {
    try {
      final response = await http.get(Uri.parse('$baseUrl/events'));
      
      if (response.statusCode == 200) {
        final List<dynamic> data = json.decode(response.body);
        return data.map((json) => Event.fromJson(json)).toList();
      } else {
        throw Exception('Failed to load events: ${response.statusCode}');
      }
    } catch (e) {
      throw Exception('Error fetching events: $e');
    }
  }

  /// Fetch all stands
  /// Note: Backend /api/stands não filtra por eventId atualmente.
  /// Filtragem deve ser feita no cliente comparando stand.eventName com event.name.
  Future<List<Stand>> getStands() async {
    try {
      final response = await http.get(Uri.parse('$baseUrl/stands'));
      
      if (response.statusCode == 200) {
        final List<dynamic> data = json.decode(response.body);
        return data.map((json) => Stand.fromJson(json)).toList();
      } else {
        throw Exception('Failed to load stands: ${response.statusCode}');
      }
    } catch (e) {
      throw Exception('Error fetching stands: $e');
    }
  }

  /// Filter stands by event name (client-side filtering)
  Future<List<Stand>> getStandsByEvent(String eventName) async {
    final allStands = await getStands();
    return allStands.where((stand) => stand.eventName == eventName).toList();
  }

  Future<List<Product>> getMenuByStandId(String standId) async {
    final url = Uri.parse('$baseUrl/stands/$standId/view_stand_menu');
    
    final response = await http.get(url); 

    if (response.statusCode == 200) {
      final List<dynamic> jsonList = json.decode(response.body); 
      
      return jsonList.map((json) => Product.fromJson(json)).toList();
    } else {
      throw Exception('Falha ao carregar o menu do stand. Código: ${response.statusCode}');
    }
  }
  
}

