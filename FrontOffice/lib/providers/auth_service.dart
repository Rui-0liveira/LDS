import 'package:flutter/material.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:frontoffice/models/auth.dart';
import 'package:frontoffice/services/api_client.dart';

class AuthService extends ChangeNotifier {
  static const String _accessTokenKey = 'access_token';
  static const String _refreshTokenKey = 'refresh_token';

  String? _accessToken;
  String? _refreshToken;
  CurrentUserDto? _currentUser;

  String? get accessToken => _accessToken;
  bool get isAuthenticated => _accessToken != null;
  CurrentUserDto? get currentUser => _currentUser;

  final ApiClient _apiClient = ApiClient();

  AuthService() {
    _loadTokens();
  }

  Future<void> _fetchCurrentUserDetails(String token) async {
    try {
      // 1. Chama a API
      final user = await _apiClient.getCurrentUser(token);

      // 2. Armazena no estado
      _currentUser = user;

      notifyListeners();
    } catch (e) {
      debugPrint('Erro ao buscar dados do utilizador: $e');
      // Se a busca falhar (token inválido/expirado), fazemos logout forçado
      await _clearTokens();
      throw Exception('Falha na autenticação. Sessão inválida.');
    }
  }

  Future<void> _loadTokens() async {
    final prefs = await SharedPreferences.getInstance();
    _accessToken = prefs.getString(_accessTokenKey);
    _refreshToken = prefs.getString(_refreshTokenKey);

    if (_accessToken != null) {
      await _fetchCurrentUserDetails(_accessToken!);
    }

    notifyListeners();
  }

  Future<void> _saveTokens(AuthResponseDto tokens) async {
    final prefs = await SharedPreferences.getInstance();
    _accessToken = tokens.access;
    _refreshToken = tokens.refresh;

    await prefs.setString(_accessTokenKey, tokens.access);
    await prefs.setString(_refreshTokenKey, tokens.refresh);

    notifyListeners();
  }

  Future<void> _clearTokens() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove(_accessTokenKey);
    await prefs.remove(_refreshTokenKey);
    _accessToken = null;
    _refreshToken = null;
    notifyListeners();
  }

  Future<void> login(String email, String password) async {
    final loginDto = LoginDto(email: email, password: password);
    final responseDto = await _apiClient.login(loginDto);

    await _saveTokens(responseDto);

    if (_accessToken != null) {
      await _fetchCurrentUserDetails(_accessToken!);
    }
  }

  Future<void> logout() async {
    if (_refreshToken != null) {
      final logoutDto = AuthResponseDto(access: '', refresh: _refreshToken!);
      await _apiClient.logout(logoutDto);
    }

    await _clearTokens();
  }

  String? getAccessToken() {
    return _accessToken;
  }
}
