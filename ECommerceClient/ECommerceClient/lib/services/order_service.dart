
import 'dart:convert';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import '../models/order.dart';
import '../models/cart_model.dart';

class OrderService {
  static const String _baseUrl = 'http://10.0.2.2:5139/api';

  /// Lấy lịch sử đơn hàng của người dùng hiện tại
  Future<List<Order>> getMyOrders() async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('auth_token');
    if (token == null) {
      throw Exception('Authentication token not found. Please log in again.');
    }

    final response = await http.get(
      Uri.parse('$_baseUrl/Orders/my-orders'),
      headers: {
        'Content-Type': 'application/json; charset=UTF-8',
        'Authorization': 'Bearer $token',
      },
    );

    if (response.statusCode == 200) {
      final List<dynamic> data = jsonDecode(utf8.decode(response.bodyBytes));
      return data.map((json) => Order.fromJson(json)).toList();
    } else if (response.statusCode == 401) {
      // Nếu token không hợp lệ, ném lỗi cụ thể để xử lý đăng xuất
      throw Exception('Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.');
    } else {
      print('Failed to load orders. Status: ${response.statusCode}, Body: ${response.body}');
      throw Exception('Không thể tải lịch sử đơn hàng.');
    }
  }

  /// Tạo một đơn hàng mới từ giỏ hàng, gửi payload khớp với OrderCreateDto của API
  Future<void> createOrder(List<CartItem> cartItems) async {
    final prefs = await SharedPreferences.getInstance();
    final token = prefs.getString('auth_token');

    if (token == null) {
      throw Exception('Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.');
    }

    final orderDetailsPayload = cartItems.map((item) {
      return {
        'ProductID': item.product.productID,
        'Quantity': item.quantity,
        'UnitPrice': item.product.price,
      };
    }).toList();

    final orderPayload = {
      'Status': "Pending",
      'OrderDetails': orderDetailsPayload,
    };

    final response = await http.post(
      Uri.parse('$_baseUrl/Orders'),
      headers: {
        'Content-Type': 'application/json; charset=UTF-8',
        'Authorization': 'Bearer $token',
      },
      body: jsonEncode(orderPayload),
    );


    if (response.statusCode == 401) {
      print('Failed to create order. Status: 401, Body: ${response.body}');
      throw Exception('Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.');
    }


    if (response.statusCode != 201) { // 201 Created
      print('Failed to create order. Status: ${response.statusCode}, Body: ${response.body}');
      String errorMessage = 'Tạo đơn hàng thất bại.';
      try {

        final errorBody = jsonDecode(utf8.decode(response.bodyBytes));
        if (errorBody is String) {
          errorMessage = errorBody;
        } else if (errorBody['title'] != null) {
          errorMessage = errorBody['title'];
        } else if (errorBody['message'] != null) {
          errorMessage = errorBody['message'];
        } else {

          errorMessage = utf8.decode(response.bodyBytes);
        }
      } catch (_) {
        errorMessage = utf8.decode(response.bodyBytes);
      }
      throw Exception(errorMessage);
    }
  }
}