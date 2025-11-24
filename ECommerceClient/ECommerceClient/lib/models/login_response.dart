
import 'account.dart';

class LoginResponse {
  final String token;
  final Account account;

  LoginResponse({required this.token, required this.account});


  factory LoginResponse.fromJson(Map<String, dynamic> json) {
    return LoginResponse(
      token: json['token'],
      // Giả sử API trả về đối tượng người dùng trong key 'user' hoặc 'account'
      account: Account.fromJson(json['user'] ?? json['account']),
    );
  }
}