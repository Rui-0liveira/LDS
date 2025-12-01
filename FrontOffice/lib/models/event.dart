import 'dart:math';

class Event {
  final String id;
  final String name;
  final String venueName;
  final DateTime startAt;
  final DateTime endAt;
  final double centerLat;
  final double centerLng;
  final double radiusMeters;

  Event({
    required this.id,
    required this.name,
    required this.venueName,
    required this.startAt,
    required this.endAt,
    required this.centerLat,
    required this.centerLng,
    required this.radiusMeters,
  });

  factory Event.fromJson(Map<String, dynamic> json) {
    return Event(
      id: json['id'],
      name: json['name'],
      venueName: json['venueName'],
      startAt: DateTime.parse(json['startAt']),
      endAt: DateTime.parse(json['endAt']),
      
      // --- CORREÇÃO AQUI ---
      // Usamos "as num" para aceitar int ou double, e depois convertemos para double.
      // Isto previne o erro "type 'int' is not a subtype of type 'double'" no Windows.
      centerLat: (json['centerLat'] as num).toDouble(),
      centerLng: (json['centerLng'] as num).toDouble(),
      radiusMeters: (json['radiusMeters'] as num).toDouble(),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'name': name,
      'venueName': venueName,
      'startAt': startAt.toIso8601String(),
      'endAt': endAt.toIso8601String(),
      'centerLat': centerLat,
      'centerLng': centerLng,
      'radiusMeters': radiusMeters,
    };
  }

  /// Calculate distance from a given location in meters
  double distanceFrom(double lat, double lng) {
    return _haversineDistance(centerLat, centerLng, lat, lng);
  }

  /// Haversine formula to calculate distance between two coordinates
  static double _haversineDistance(double lat1, double lon1, double lat2, double lon2) {
    const double earthRadius = 6371000; // meters
    final dLat = _toRadians(lat2 - lat1);
    final dLon = _toRadians(lon2 - lon1);
    
    final a = sin(dLat / 2) * sin(dLat / 2) +
        cos(_toRadians(lat1)) * cos(_toRadians(lat2)) *
        sin(dLon / 2) * sin(dLon / 2);
    
    final c = 2 * atan2(sqrt(a), sqrt(1 - a));
    return earthRadius * c;
  }

  static double _toRadians(double degrees) {
    return degrees * (pi / 180);
  }
}