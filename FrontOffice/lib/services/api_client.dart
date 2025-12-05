import 'dart:convert';
import 'dart:io';
import 'package:http/http.dart' as http;
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:frontoffice/models/event.dart';
import 'package:frontoffice/models/stand.dart';
import 'package:frontoffice/models/product.dart';
import 'package:frontoffice/models/post.dart';
import 'package:frontoffice/models/auth.dart';
import 'package:frontoffice/models/order.dart';

/// Thin wrapper around the REST API used by the Flutter client.
class ApiClient {
  /// Resolves the base URL depending on platform (web/emulator/device).
  static String get baseUrl {
    if (kIsWeb) {
      return 'http://localhost:5000/api'; 
    }
    
    if (Platform.isAndroid) {
      return 'http://10.0.2.2:5000/api'; 
    }

    return 'http://localhost:5000/api'; 
  }

  /// Returns all events exposed by the backend.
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


  /// Returns every stand regardless of event.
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

  /// Filters the cached stands list by [eventName].
  Future<List<Stand>> getStandsByEvent(String eventName) async {
    final allStands = await getStands();
    return allStands.where((stand) => stand.eventName == eventName).toList();
  }
  /// Queries the API for stands associated with [eventId].
  Future<List<Stand>> getStandsByEventId(String eventId) async {
    try {
      final response =
          await http.get(Uri.parse('$baseUrl/clients/get_event/$eventId/stands'));

      if (response.statusCode == 200) {
        final List<dynamic> data = json.decode(response.body);
        return data.map((json) => Stand.fromJson(json)).toList();
      } else if (response.statusCode == 404) {
        return [];
      } else {
        throw Exception(
            'Failed to load stands for event: ${response.statusCode}');
      }
    } catch (e) {
      throw Exception('Error fetching stands for event: $e');
    }
  }

  /// Retrieves the menu for a specific stand.
  Future<List<Product>> getMenuByStandId(String standId) async {
    final url = Uri.parse('$baseUrl/stands/$standId/view_stand_menu');

    final response = await http.get(url);

    if (response.statusCode == 200) {
      final List<dynamic> jsonList = json.decode(response.body);

      return jsonList.map((json) => Product.fromJson(json)).toList();
    } else {
      throw Exception(
          'Falha ao carregar o menu do stand. Código: ${response.statusCode}');
    }
  }

  /// Returns feed posts for the stand; 404 translates into an empty list.
  Future<List<FeedPost>> getFeedByStandId(String standId) async {
    final url = Uri.parse('$baseUrl/stands/view_feed/$standId');

    final response = await http.get(url);

    if (response.statusCode == 200) {
      final List<dynamic> jsonList = json.decode(response.body);
      return jsonList.map((j) => FeedPost.fromJson(j)).toList();
    } else if (response.statusCode == 404) {
      return [];
    } else {
      throw Exception(
          'Falha ao carregar feed do stand. Código: ${response.statusCode}');
    }
  }

  /// Authenticates a client using email/password.
  Future<AuthResponseDto> login(LoginDto dto) async {
    final url = Uri.parse('$baseUrl/auth/login');

    final response = await http.post(
      url,
      headers: {
        'Content-Type': 'application/json',
        'X-Client-App': 'FrontOffice',
      },
      body: json.encode(dto.toJson()),
    );

    if (response.statusCode == 200) {
      return AuthResponseDto.fromJson(json.decode(response.body));
    } else if (response.statusCode == 401) {
      throw Exception('Credenciais inválidas.');
    } else {
      throw Exception('Falha no login: ${response.statusCode}');
    }
  }

  /// Signals the API to invalidate the refresh token.
  Future<void> logout(AuthResponseDto dto) async {
    final url = Uri.parse('$baseUrl/auth/logout');

    await http.post(
      url,
      headers: {
        'Content-Type': 'application/json',
        'X-Client-App': 'FrontOffice',
      },
      body: json.encode(dto.toJson()),
    );
  }

  /// Sends an authenticated POST request with a JSON body.
  Future<http.Response> postAuthenticated(Uri url,
      {required Object body, required String accessToken}) async {
    final headers = {
      'Content-Type': 'application/json',
      'Authorization': 'Bearer $accessToken',
      'X-Client-App': 'FrontOffice',
    };

    return await http.post(
      url,
      headers: headers,
      body: json.encode(body),
    );
  }

  /// Sends an authenticated GET request.
  Future<http.Response> getAuthenticated(Uri url,
      {required String accessToken}) async {
    final headers = {
      'Content-Type': 'application/json',
      'Authorization': 'Bearer $accessToken',
      'X-Client-App': 'FrontOffice',
    };

    return await http.get(url, headers: headers);
  }

  /// Fetches the current user profile from `/auth/me`.
  Future<CurrentUserDto> getCurrentUser(String accessToken) async {
    final url = Uri.parse('$baseUrl/auth/me');

    final response = await getAuthenticated(
      url,
      accessToken: accessToken,
    );

    if (response.statusCode == 200) {
      return CurrentUserDto.fromJson(json.decode(response.body));
    } else if (response.statusCode == 401) {
      throw Exception(
          'Token expirado ou inválido. Necessário re-autenticação.');
    } else {
      throw Exception(
          'Falha ao carregar dados do utilizador: ${response.statusCode}');
    }
  }

  /// Retrieves the full order history for a client.
  Future<List<OrderSummaryDto>> getAllOrdersByClient(
      String clientId, String accessToken) async {
    final url = Uri.parse('$baseUrl/clients/$clientId/list_all_orders');

    final response = await getAuthenticated(url, accessToken: accessToken);

    if (response.statusCode == 200) {
      final List<dynamic> jsonList = json.decode(response.body);
      return jsonList.map((json) => OrderSummaryDto.fromJson(json)).toList();
    } else if (response.statusCode == 404 &&
        response.body.contains("Orders not found")) {
      return [];
    } else {
      throw Exception('Falha ao carregar encomendas: ${response.statusCode}');
    }
  }

  /// Returns only orders that are currently being processed.
  Future<List<OrderProgressDto>> getOrdersInProgress(
      String clientId, String accessToken) async {
    final url = Uri.parse('$baseUrl/clients/$clientId/get_orders_in_progress');

    final response = await getAuthenticated(url, accessToken: accessToken);

    if (response.statusCode == 200) {
      final List<dynamic> jsonList = json.decode(response.body);
      return jsonList.map((json) => OrderProgressDto.fromJson(json)).toList();
    } else if (response.statusCode == 404) {
      return [];
    } else {
      throw Exception(
          'Falha ao carregar encomendas em progresso: ${response.statusCode}');
    }
  }

  /// Retrieves detailed information for a specific order.
  Future<OrderDetailsDto?> getOrderDetails(
      String clientId, String orderId, String accessToken) async {
    final url = Uri.parse('$baseUrl/orders/$clientId/view_order/$orderId');

    final response = await getAuthenticated(url, accessToken: accessToken);

    if (response.statusCode == 200) {
      final List<dynamic> jsonList = json.decode(response.body);

      if (jsonList.isEmpty) {
        return null;
      }

      return OrderDetailsDto.fromJson(jsonList.first);
    } else if (response.statusCode == 404) {
      return null;
    } else {
      throw Exception(
          'Falha ao carregar detalhes da encomenda: ${response.statusCode}');
    }
  }

  /// Creates a new order and returns the raw response map.
  Future<Map<String, dynamic>> createOrder(
      OrderCreateDto dto, String accessToken) async {
    final url = Uri.parse('$baseUrl/orders/create_order');

    final response = await postAuthenticated(
      url,
      body: dto.toJson(),
      accessToken: accessToken,
    );

    if (response.statusCode == 201) {
      return json.decode(response.body) as Map<String, dynamic>;
    }

    String message = 'Falha ao criar encomenda. Código: ${response.statusCode}';
    dynamic decoded;
    try {
      if (response.body.isNotEmpty) {
        decoded = json.decode(response.body);
      }
    } catch (_) {
      decoded = null;
    }

    if (decoded is Map<String, dynamic>) {
      if (decoded.containsKey('message')) {
        message = decoded['message']!.toString();
      } else if (decoded.values.isNotEmpty) {
        message = decoded.values.first.toString();
      }
    } else if (decoded is List && decoded.isNotEmpty) {
      message = decoded.first.toString();
    } else if (decoded is String && decoded.trim().isNotEmpty) {
      message = decoded.trim();
    } else {
      final bodyTrimmed = response.body.trim();
      if (bodyTrimmed.isNotEmpty) {
        message = bodyTrimmed;
      }
    }

    throw Exception(message);
  }
}
