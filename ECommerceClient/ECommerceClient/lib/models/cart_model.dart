
import 'package:flutter/material.dart';
import 'product.dart';

class CartItem {
  final Product product;
  int quantity;

  CartItem({required this.product, required this.quantity});
}

class CartModel extends ChangeNotifier {
  final List<CartItem> _items = [];

  List<CartItem> get items => _items;

  double get totalPrice =>
      _items.fold(0, (sum, item) => sum + (item.product.price * item.quantity));

  void add(Product product, int quantity) {
    // Kiểm tra sản phẩm đã có trong giỏ chưa
    final index =
        _items.indexWhere((item) => item.product.productID == product.productID);
    if (index != -1) {
      _items[index].quantity += quantity;
    } else {
      _items.add(CartItem(product: product, quantity: quantity));
    }
    notifyListeners();
  }

  void remove(Product product) {
    _items.removeWhere((item) => item.product.productID == product.productID);
    notifyListeners();
  }

  void clear() {
    _items.clear();
    notifyListeners();
  }

  // Tăng số lượng sản phẩm
  void increaseQuantity(Product product) {
    final index =
        _items.indexWhere((item) => item.product.productID == product.productID);
    if (index != -1) {
      _items[index].quantity++;
      notifyListeners();
    }
  }

  // Giảm số lượng sản phẩm
  void decreaseQuantity(Product product) {
    final index =
        _items.indexWhere((item) => item.product.productID == product.productID);
    if (index != -1) {
      if (_items[index].quantity > 1) {
        _items[index].quantity--;
      } else {
        // Nếu số lượng là 1, xóa sản phẩm khỏi giỏ hàng
        remove(product);
      }
      notifyListeners();
    }
  }
}