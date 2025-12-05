import 'package:flutter/foundation.dart';

/// Represents a single line inside the shopping cart.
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

  /// Line total computed from price and quantity.
  double get total => price * quantity;
}

/// Client-side cart that enforces single-stand orders.
class Cart extends ChangeNotifier {
  final List<CartItem> _items = [];
  String? _standId;
  String? _standName;

  List<CartItem> get items => List.unmodifiable(_items);
  String? get standId => _standId;
  String? get standName => _standName;

  int get itemCount => _items.fold(0, (sum, item) => sum + item.quantity);

  double get subtotal => _items.fold(0.0, (sum, item) => sum + item.total);
  double get totalAmount => subtotal;

  bool get isEmpty => _items.isEmpty;

  /// Returns whether items from [standId] can be added without clearing.
  bool canAddFromStand(String standId) =>
      _standId == null || _standId == standId;

  /// Returns the quantity currently set for [productId].
  int quantityFor(String productId) {
    final index = _items.indexWhere((item) => item.productId == productId);
    if (index == -1) return 0;
    return _items[index].quantity;
  }

  /// Adds a new product line or increments an existing one.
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

  /// Removes a product line entirely from the cart.
  void removeItem(String productId) {
    _items.removeWhere((item) => item.productId == productId);
    _resetStandIfEmpty();
    notifyListeners();
  }

  /// Updates the quantity; removes the line when [quantity] <= 0.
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

  /// Empties the cart and clears associated stand metadata.
  void clear() {
    _items.clear();
    _standId = null;
    _standName = null;
    notifyListeners();
  }

  /// Clears cached stand info when there are no items remaining.
  void _resetStandIfEmpty() {
    if (_items.isEmpty) {
      _standId = null;
      _standName = null;
    }
  }
}
