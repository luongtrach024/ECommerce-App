
import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/account.dart';
import '../models/login_response.dart';

class AccountService {
  static const String _baseUrl = 'http://10.0.2.2:5139/api';

  /// Đăng nhập và trả về đối tượng LoginResponse.
  Future<LoginResponse> login(String username, String password) async {
    final response = await http.post(
      Uri.parse('$_baseUrl/Accounts/login'),
      headers: {'Content-Type': 'application/json; charset=UTF-8'},
      body: jsonEncode(<String, String>{
        'username': username,
        'password': password,
      }),
    );

    if (response.statusCode == 200) {
      final decodedBody = utf8.decode(response.bodyBytes);
      return LoginResponse.fromJson(jsonDecode(decodedBody));
    } else {
      print('Failed to login. Status: ${response.statusCode}, Body: ${response.body}');
      throw Exception('Tài khoản hoặc mật khẩu không đúng.');
    }
  }

  /// Đăng ký tài khoản mới và trả về đối tượng LoginResponse.
  Future<LoginResponse> register({
    required String username,
    required String email,
    required String fullName,
    required String password,
  }) async {
    final uri = Uri.parse('$_baseUrl/Accounts/register');
    final body = {
      'username': username,
      'email': email,
      'fullName': fullName,
      'password': password,
    };

    final response = await http.post(
      uri,
      headers: {'Content-Type': 'application/json; charset=UTF-8'},
      body: jsonEncode(body),
    );

    if (response.statusCode == 200) {
      final decodedBody = utf8.decode(response.bodyBytes);
      return LoginResponse.fromJson(jsonDecode(decodedBody));
    } else {
      String message = 'Đăng ký thất bại: ${response.statusCode}';
      try {
        final decoded = utf8.decode(response.bodyBytes);
        message = jsonDecode(decoded);
      } catch (_) {}
      print('Failed to register. Status: ${response.statusCode}, Body: ${response.body}');
      throw Exception(message);
    }
  }

  /// Lấy thông tin tài khoản hiện tại bằng token.
  Future<Account> getAccountInfo(String token) async {
    // Sửa endpoint từ 'profile' thành 'info' để khớp với API
    final response = await http.get(
      Uri.parse('$_baseUrl/Accounts/info'),
      headers: {
        'Content-Type': 'application/json; charset=UTF-8',
        'Authorization': 'Bearer $token',
      },
    );

    if (response.statusCode == 200) {
      final decodedBody = utf8.decode(response.bodyBytes);
      return Account.fromJson(jsonDecode(decodedBody));
    } else {
      print('Failed to get account info. Status: ${response.statusCode}, Body: ${response.body}');
      throw Exception('Không thể lấy thông tin tài khoản.');
    }
  }

  /// Gửi yêu cầu đổi mật khẩu đến API.
  Future<void> changePassword(String token, String currentPassword, String newPassword) async {
    final response = await http.post(
      Uri.parse('$_baseUrl/Accounts/change-password'),
      headers: {
        'Content-Type': 'application/json; charset=UTF-8',
        'Authorization': 'Bearer $token',
      },
      body: jsonEncode({
        'currentPassword': currentPassword,
        'newPassword': newPassword,
      }),
    );

    if (response.statusCode != 200 && response.statusCode != 204) {
      String errorMessage = 'Đổi mật khẩu thất bại.';
      try {
        final errorBody = jsonDecode(response.body);
        if (errorBody['message'] != null) {
          errorMessage = errorBody['message'];
        }
      } catch (e) {
        // Bỏ qua nếu body không phải là JSON
      }
      print('Failed to change password. Status: ${response.statusCode}, Body: ${response.body}');
      throw Exception(errorMessage);
    }
  }
}