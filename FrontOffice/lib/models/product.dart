import 'package:flutter/foundation.dart'; 

/// Menu item offered by a stand inside an event.
@immutable 
class Product {
  final String id;
  final String name;
  final String description;
  final double price;
  final String productType;
  final bool isActive;

  const Product({
    required this.id,
    required this.name,
    required this.description,
    required this.price,
    required this.productType,
    required this.isActive,
  });

  /// Restores a product from the stand catalog API.
  factory Product.fromJson(Map<String, dynamic> json) {
    return Product(
      id: json['id'],
      name: json['name'],
      description: json['description'] ?? '', 
      price: json['price'].toDouble(), 
      productType: json['productType'],
      isActive: json['isActive'],
    );
  }
}