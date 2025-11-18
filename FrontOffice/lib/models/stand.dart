class Stand {
  final String id;
  final String name;
  final String email;
  final String status;
  final String type;
  final String eventName;
  final double locationLat;
  final double locationLng;

  Stand({
    required this.id,
    required this.name,
    required this.email,
    required this.status,
    required this.type,
    required this.eventName,
    required this.locationLat,
    required this.locationLng,
  });

  factory Stand.fromJson(Map<String, dynamic> json) {
    return Stand(
      id: json['id'],
      name: json['name'],
      email: json['email'],
      status: json['status'],
      type: json['type'],
      eventName: json['eventName'],
      locationLat: json['locationLat'].toDouble(),
      locationLng: json['locationLng'].toDouble(),
    );
  }

  bool get isOpen => status.toUpperCase() == 'OPEN';
}
