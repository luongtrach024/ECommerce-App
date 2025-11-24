
    import 'role.dart';

    class Account {
      final int accountID;
      final String username;
      final String email;
      final String fullName;
      final Role role; // Thay thế int roleID bằng đối tượng Role

      Account({
        required this.accountID,
        required this.username,
        required this.email,
        required this.fullName,
        required this.role,
      });

      factory Account.fromJson(Map<String, dynamic> json) {
        return Account(
          accountID: json['accountID'],
          username: json['username'],
          email: json['email'],
          fullName: json['fullName'],
          // Giả sử JSON trả về một đối tượng 'role' lồng nhau
          role: Role.fromJson(json['role']),
        );
      }

      Map<String, dynamic> toJson() {
        return {
          'accountID': accountID,
          'username': username,
          'email': email,
          'fullName': fullName,
          'role': role.toJson(),
        };
      }
    }