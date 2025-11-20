import 'package:flutter/foundation.dart';

@immutable
class LoginDto {
  final String email;
  final String password;

  const LoginDto({required this.email, required this.password});

  Map<String, dynamic> toJson() {
    return {
      'Email': email, // O casing (maísculas/minúsculas) deve ser igual ao C# (LoginDto)
      'Password': password, 
    };
  }
}

@immutable
class AuthResponseDto {
  final String access; // O token JWT (acesso)
  final String refresh; // O token para renovar

  const AuthResponseDto({required this.access, required this.refresh});

  factory AuthResponseDto.fromJson(Map<String, dynamic> json) {
    return AuthResponseDto(
      access: json['access'],
      refresh: json['refresh'],
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'Access': access, // O C# espera este nome para o refresh
      'Refresh': refresh, 
    };
  }
}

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