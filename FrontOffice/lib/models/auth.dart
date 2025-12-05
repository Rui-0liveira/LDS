import 'package:flutter/foundation.dart';

/// Payload used when requesting a login token from the API.
@immutable
class LoginDto {
  final String email;
  final String password;

  const LoginDto({required this.email, required this.password});

  /// Serialises the DTO into the format expected by the backend.
  Map<String, dynamic> toJson() {
    return {
      'Email': email,
      'Password': password, 
    };
  }
}

/// Data returned by the API when an authentication request succeeds.
@immutable
class AuthResponseDto {
  final String access; 
  final String refresh;

  const AuthResponseDto({required this.access, required this.refresh});

  /// Creates an instance from a backend response body.
  factory AuthResponseDto.fromJson(Map<String, dynamic> json) {
    return AuthResponseDto(
      access: json['access'],
      refresh: json['refresh'],
    );
  }

  /// Serialises both issued tokens, e.g. when caching them locally.
  Map<String, dynamic> toJson() {
    return {
      'Access': access, 
      'Refresh': refresh, 
    };
  }
}

/// Snapshot of the authenticated user returned by `/auth/me`.
@immutable
class CurrentUserDto {
  final String id;
  final String email;
  final String name;
  final String userType;

  final String? standType;
  final String? standStatus;

  const CurrentUserDto({
    required this.id,
    required this.email,
    required this.name,
    required this.userType,
    this.standType,
    this.standStatus,
  });

  /// Builds the DTO from the server payload.
  factory CurrentUserDto.fromJson(Map<String, dynamic> json) {
    return CurrentUserDto(
      id: json['id'],
      email: json['email'],
      name: json['name'],
      userType: json['userType'],
      standType: json['standType'],
      standStatus: json['standStatus'],
    );
  }
}