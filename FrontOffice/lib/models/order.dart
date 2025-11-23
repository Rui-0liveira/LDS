import 'package:flutter/foundation.dart';

@immutable
class OrderSummaryDto {
  final String id;
  final String? standName;
  final String? clientName;
  final String status;
  final DateTime placedAt;

  const OrderSummaryDto({
    required this.id,
    this.standName,
    this.clientName,
    required this.status,
    required this.placedAt,
  });

  factory OrderSummaryDto.fromJson(Map<String, dynamic> json) {
    return OrderSummaryDto(
      id: json['id'],
      standName: json['standName'],
      clientName: json['clientName'],
      status: json['status'],
      placedAt: DateTime.parse(json['placedAt']),
    );
  }
}

@immutable
class OrderProgressDto {
  final String id;
  final String name; 
  final int? queuePosition;
  final int? etaMinutes;

  const OrderProgressDto({
    required this.id,
    required this.name,
    this.queuePosition,
    this.etaMinutes,
  });

  factory OrderProgressDto.fromJson(Map<String, dynamic> json) {
    return OrderProgressDto(
      id: json['id'],
      name: json['name'],
      queuePosition: json['queuePosition'],
      etaMinutes: json['etaMinutes'],
    );
  }
}

// --- DTOs para Escrita (Input para o Backend) ---

@immutable
class OrderItemDto {
  final String productId;
  final int quantity;

  const OrderItemDto({required this.productId, required this.quantity});

  Map<String, dynamic> toJson() {
    return {
      'ProductId': productId,
      'Quantity': quantity,
    };
  }
}

@immutable
class OrderCreateDto {
  final String clientId;
  final String eventId;
  final List<OrderItemDto> items;
  final String pickupCode;
  final double clientLat;
  final double clientLng;

  const OrderCreateDto({
    required this.clientId,
    required this.eventId,
    required this.items,
    required this.pickupCode,
    required this.clientLat,
    required this.clientLng,
  });

  Map<String, dynamic> toJson() {
    return {
      'ClientId': clientId,
      'EventId': eventId,
      'Items': items.map((i) => i.toJson()).toList(), 
      'PickupCode': pickupCode,
      'ClientLat': clientLat,
      'ClientLng': clientLng,
    };
  }
}

