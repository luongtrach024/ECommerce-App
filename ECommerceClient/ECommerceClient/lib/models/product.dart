
import 'category.dart';

class Product {
  final int productID;
  final int categoryID;
  final Category? category; // Có thể là null nếu API không trả về
  final String productName;
  final String description;
  final double price;
  final int stockQuantity;
  final String? imageUrl; // Có thể là null
  final DateTime createdAt;

  Product({
    required this.productID,
    required this.categoryID,
    this.category,
    required this.productName,
    required this.description,
    required this.price,
    required this.stockQuantity,
    this.imageUrl,
    required this.createdAt,
  });

  // Factory constructor để tạo một Product từ JSON
  factory Product.fromJson(Map<String, dynamic> json) {
    return Product(
      productID: json['productID'],
      categoryID: json['categoryID'],
      // Kiểm tra xem category có tồn tại và không null trước khi phân tích
      category: json['category'] != null ? Category.fromJson(json['category']) : null,
      productName: json['productName'],
      description: json['description'],
      // Chuyển đổi từ kiểu 'num' (có thể là int hoặc double) sang double
      price: (json['price'] as num).toDouble(),
      stockQuantity: json['stockQuantity'],
      imageUrl: json['imageUrl'],
      // Chuyển đổi chuỗi ngày tháng từ API thành đối tượng DateTime
      createdAt: DateTime.parse(json['createdAt']),
    );
  }

  // Tạo bản sao của đối tượng với các thuộc tính được cập nhật
  Product copyWith({
    int? productID,
    int? categoryID,
    Category? category,
    String? productName,
    String? description,
    double? price,
    int? stockQuantity,
    String? imageUrl,
    DateTime? createdAt,
  }) {
    return Product(
      productID: productID ?? this.productID,
      categoryID: categoryID ?? this.categoryID,
      category: category ?? this.category,
      productName: productName ?? this.productName,
      description: description ?? this.description,
      price: price ?? this.price,
      stockQuantity: stockQuantity ?? this.stockQuantity,
      imageUrl: imageUrl ?? this.imageUrl,
      createdAt: createdAt ?? this.createdAt,
    );
  }


  Map<String, dynamic> toJson() {
    return {
      'productID': productID,
      'categoryID': categoryID,
      'category': category?.toJson(),
      'productName': productName,
      'description': description,
      'price': price,
      'stockQuantity': stockQuantity,
      'imageUrl': imageUrl,
      'createdAt': createdAt.toIso8601String(),
    };
  }

}