
import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/product.dart';

class ProductService {

  final String _baseUrl = 'http://10.0.2.2:5139/api/products';

  Future<List<Product>> getProducts() async {
    final response = await http.get(Uri.parse(_baseUrl));

    if (response.statusCode == 200) {

      List<dynamic> body = jsonDecode(response.body);
      List<Product> products = body
          .map(
            (dynamic item) => Product.fromJson(item as Map<String, dynamic>),
          )
          .toList();
      return products;
    } else {
      throw Exception('Failed to load products from API');
    }
  }
}