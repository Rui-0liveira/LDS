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
      centerLat: json['centerLat'],
      centerLng: json['centerLng'],
      radiusMeters: json['radiusMeters'].toDouble(),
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
    
    final a = (dLat / 2).sin() * (dLat / 2).sin() +
        _toRadians(lat1).cos() * _toRadians(lat2).cos() *
        (dLon / 2).sin() * (dLon / 2).sin();
    
    final c = 2 * (a.sqrt()).atan2((1 - a).sqrt());
    return earthRadius * c;
  }

  static double _toRadians(double degrees) {
    return degrees * (3.141592653589793 / 180);
  }
}
