import 'package:flutter/foundation.dart';

/// Lightweight projection used on the orders list screens.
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

  /// Restores the summary from an API payload.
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

/// Live progress information emitted by the queue endpoint.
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

  /// Rebuilds the DTO from the polling response.
  factory OrderProgressDto.fromJson(Map<String, dynamic> json) {
    return OrderProgressDto(
      id: json['id'],
      name: json['name'],
      queuePosition: json['queuePosition'],
      etaMinutes: json['etaMinutes'],
    );
  }
}


/// Minimal representation of a single item while creating an order.
@immutable
class OrderItemDto {
  final String productId;
  final int quantity;

  const OrderItemDto({required this.productId, required this.quantity});

  /// Serialises the order line to the backend schema.
  Map<String, dynamic> toJson() {
    return {
      'ProductId': productId,
      'Quantity': quantity,
    };
  }
}

/// Body sent when a client confirms an order at a stand.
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

  /// Converts the request into the API format.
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

/// Read model for each item when displaying an existing order.
@immutable
class OrderItemDetailsDto {
  final String productId;
  final String? productName;
  final int quantity;
  final double unitPrice;
  final double lineTotal;

  const OrderItemDetailsDto({
    required this.productId,
    this.productName,
    required this.quantity,
    required this.unitPrice,
    required this.lineTotal,
  });

  /// Creates a detailed item, ensuring numeric values stay doubles.
  factory OrderItemDetailsDto.fromJson(Map<String, dynamic> json) {
    return OrderItemDetailsDto(
      productId: json['productId'],
      productName: json['productName'],
      quantity: json['quantity'],
      unitPrice: (json['unitPrice'] as num).toDouble(), 
      lineTotal: (json['lineTotal'] as num).toDouble(),
    );
  }
}

/// Full order details used on the order detail page.
@immutable
class OrderDetailsDto {
  final String? standName;
  final String? clientName;
  final String pickupCode;
  final String status;
  final DateTime placedAt;
  final double totalAmount;
  final List<OrderItemDetailsDto> items; 

  const OrderDetailsDto({
    this.standName,
    this.clientName,
    required this.pickupCode,
    required this.status,
    required this.placedAt,
    required this.totalAmount,
    required this.items,
  });

  /// Builds the full order representation, including nested items.
  factory OrderDetailsDto.fromJson(Map<String, dynamic> json) {
    final itemsList = json['items'] as List;
    final items = itemsList.map((i) => OrderItemDetailsDto.fromJson(i)).toList();

    return OrderDetailsDto(
      standName: json['standName'],
      clientName: json['clientName'],
      pickupCode: json['pickupCode'],
      status: json['status'],
      placedAt: DateTime.parse(json['placedAt']),
      totalAmount: (json['totalAmount'] as num).toDouble(),
      items: items,
    );
  }
}

