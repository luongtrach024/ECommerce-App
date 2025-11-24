
import 'product.dart';

class OrderDetail {
  final int orderDetailID;
  final int orderID;
  final int productID;
  final Product? product;
  final int quantity;
  final double unitPrice;

  OrderDetail({
    required this.orderDetailID,
    required this.orderID,
    required this.productID,
    this.product,
    required this.quantity,
    required this.unitPrice,
  });

  factory OrderDetail.fromJson(Map<String, dynamic> json) {
    final productJson = json['Product'] ?? json['product'];
    final int pid = json['ProductID'] ??
        json['productID'] ??
        (productJson != null ? (productJson['ProductID'] ?? productJson['productID']) as int : 0);

    return OrderDetail(
      orderDetailID: json['OrderDetailID'] ??
          json['orderDetailID'] ??
          json['orderDetailId'] ??
          0,
      orderID: json['OrderID'] ?? json['orderId'] ?? 0,
      productID: pid,
      product: productJson != null ? Product.fromJson(productJson as Map<String, dynamic>) : null,
      quantity: (json['Quantity'] ?? json['quantity'] ?? 0) as int,
      unitPrice: (json['UnitPrice'] ?? json['unitPrice'] ?? 0).toDouble(),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      // Chuyển các key thành PascalCase để khớp với API
      if (orderDetailID != 0) 'OrderDetailID': orderDetailID,
      if (orderID != 0) 'OrderID': orderID,
      'ProductID': productID,
      'Quantity': quantity,
      'UnitPrice': unitPrice,
      // Không gửi đối tượng Product đầy đủ khi tạo mới
      // if (product != null) 'Product': product!.toJson(),
    };
  }
}