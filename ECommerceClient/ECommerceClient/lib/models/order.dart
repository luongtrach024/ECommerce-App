
import 'account.dart';
import 'order_detail.dart';

class Order {
  final int orderID;
  final int accountID;
  final Account? account;
  final DateTime? orderDate;
  final double totalAmount;
  final String? status;
  final List<OrderDetail> orderDetails;

  Order({
    required this.orderID,
    required this.accountID,
    this.account,
    this.orderDate,
    required this.totalAmount,
    this.status,
    required this.orderDetails,
  });

  factory Order.fromJson(Map<String, dynamic> json) {
    final accountJson = json['Account'] ?? json['account'];
    final detailsJson = json['OrderDetails'] ?? json['orderDetails'] ?? json['OrderItems'] ?? [];
    // Lấy giá trị ngày tháng từ 'OrderDate' hoặc 'orderDate'
    final dateString = json['OrderDate'] ?? json['orderDate'];

    return Order(
      orderID: json['OrderID'] ?? json['orderID'] ?? json['id'] ?? 0,
      accountID: json['AccountID'] ??
          json['accountID'] ??
          (accountJson != null ? (accountJson['AccountID'] ?? accountJson['accountID']) as int : 0),
      account: accountJson != null ? Account.fromJson(accountJson as Map<String, dynamic>) : null,
      // Chuyển đổi chuỗi ngày tháng thành đối tượng DateTime
      orderDate: dateString != null ? DateTime.tryParse(dateString) : null,
      totalAmount: (json['TotalAmount'] ?? json['totalAmount'] ?? json['Total'] ?? 0).toDouble(),
      status: (json['Status'] ?? json['status']) as String?,
      orderDetails: (detailsJson as List)
          .map((e) => OrderDetail.fromJson(e as Map<String, dynamic>))
          .toList(),
    );
  }

  Map<String, dynamic> toJson() {
    return {
      if (orderID != 0) 'OrderID': orderID,
      'AccountID': accountID,
      if (orderDate != null) 'OrderDate': orderDate!.toIso8601String(),
      'TotalAmount': totalAmount,
      if (status != null) 'Status': status,
      'OrderDetails': orderDetails.map((d) => d.toJson()).toList(),
    };
  }
}