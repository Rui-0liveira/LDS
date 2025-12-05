/// Aggregates the public information published for a stand.
class Stand {
  final String id;
  final String name;
  final String email;
  final String status;
  final String type;
  final String eventName;
  final double locationLat;
  final double locationLng;
  final double? grade;
  final double? averageDeliveryTime;

  Stand({
    required this.id,
    required this.name,
    required this.email,
    required this.status,
    required this.type,
    required this.eventName,
    required this.locationLat,
    required this.locationLng,
    this.grade,
    this.averageDeliveryTime,
  });

  /// Normalises legacy API responses into a single structure.
  factory Stand.fromJson(Map<String, dynamic> json) {
    double? _toNullableDouble(dynamic value) {
      if (value == null) return null;
      if (value is num) return value.toDouble();
      return double.tryParse(value.toString());
    }

    final location = json['location'] ?? json['Location'];
    final latValue = json['locationLat'] ?? json['LocationLat'] ?? location?['lat'] ?? location?['Lat'];
    final lngValue = json['locationLng'] ?? json['LocationLng'] ?? location?['lng'] ?? location?['Lng'];

    return Stand(
      id: json['id'] ?? json['Id'],
      name: json['name'] ?? json['Name'] ?? 'Stand',
      email: json['email'] ?? json['Email'] ?? '',
      status: (json['status'] ?? json['Status'] ?? '').toString(),
      type: (json['type'] ?? json['Type'] ?? '').toString(),
      eventName: json['eventName'] ?? json['EventName'] ?? '',
      locationLat: _toNullableDouble(latValue) ?? 0,
      locationLng: _toNullableDouble(lngValue) ?? 0,
      grade: _toNullableDouble(json['grade'] ?? json['Grade']),
      averageDeliveryTime:
          _toNullableDouble(json['averageDeliveryTime'] ?? json['AverageDeliveryTime']),
    );
  }

  /// Convenience flag used to toggle UI actions.
  bool get isOpen => status.toUpperCase() == 'OPEN';
}
