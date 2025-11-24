
import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/category.dart';

class CategoryService {

  final String _baseUrl = 'http://10.0.2.2:5139/api/categories';

  Future<List<Category>> getCategories() async {
    final response = await http.get(Uri.parse(_baseUrl));

    if (response.statusCode == 200) {
      // Nếu server trả về phản hồi OK (200),
      // thì phân tích cú pháp JSON.
      List<dynamic> body = jsonDecode(response.body);
      List<Category> categories = body
          .map(
            (dynamic item) => Category.fromJson(item as Map<String, dynamic>),
          )
          .toList();
      return categories;
    } else {
      // Nếu phản hồi không OK, thì ném ra một exception.
      throw Exception('Failed to load categories from API');
    }
  }
}