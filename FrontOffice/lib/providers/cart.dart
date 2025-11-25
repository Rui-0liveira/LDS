import 'package:flutter/foundation.dart';

class CartItem {
  final String productId;
  final String productName;
  final double price;
  int quantity;

  CartItem({
    required this.productId,
    required this.productName,
    required this.price,
    this.quantity = 1,
  });

  double get total => price * quantity;
}

class Cart extends ChangeNotifier {
  final List<CartItem> _items = [];
  String? _standId;
  String? _standName;

  List<CartItem> get items => List.unmodifiable(_items);
  String? get standId => _standId;
  String? get standName => _standName;

  int get itemCount => _items.fold(0, (sum, item) => sum + item.quantity);

  double get subtotal => _items.fold(0.0, (sum, item) => sum + item.total);
  double get totalAmount => subtotal; // Placeholder for future fees

  bool get isEmpty => _items.isEmpty;

  bool canAddFromStand(String standId) =>
      _standId == null || _standId == standId;

  int quantityFor(String productId) {
    final index = _items.indexWhere((item) => item.productId == productId);
    if (index == -1) return 0;
    return _items[index].quantity;
  }

  bool addItem({
    required String standId,
    required String standName,
    required String productId,
    required String productName,
    required double price,
    int quantity = 1,
  }) {
    if (!canAddFromStand(standId)) {
      return false;
    }

    if (quantity < 1) quantity = 1;

    _standId ??= standId;
    _standName ??= standName;

    final existingIndex =
        _items.indexWhere((item) => item.productId == productId);
    if (existingIndex >= 0) {
      _items[existingIndex].quantity += quantity;
    } else {
      _items.add(CartItem(
        productId: productId,
        productName: productName,
        price: price,
        quantity: quantity,
      ));
    }

    notifyListeners();
    return true;
  }

  void removeItem(String productId) {
    _items.removeWhere((item) => item.productId == productId);
    _resetStandIfEmpty();
    notifyListeners();
  }

  void updateQuantity(String productId, int quantity) {
    final existingIndex =
        _items.indexWhere((item) => item.productId == productId);
    if (existingIndex < 0) return;

    if (quantity > 0) {
      _items[existingIndex].quantity = quantity;
    } else {
      _items.removeAt(existingIndex);
    }

    _resetStandIfEmpty();
    notifyListeners();
  }

  /// Clear all items from cart (used when changing events)
  void clear() {
    _items.clear();
    _standId = null;
    _standName = null;
    notifyListeners();
  }

  void _resetStandIfEmpty() {
    if (_items.isEmpty) {
      _standId = null;
      _standName = null;
    }
  }
}
