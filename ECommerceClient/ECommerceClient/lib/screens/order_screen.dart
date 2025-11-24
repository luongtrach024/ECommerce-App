
import 'package:flutter/material.dart';
import 'package:intl/intl.dart';
import 'package:provider/provider.dart';

import '../models/order.dart';
import '../models/cart_model.dart';
import '../services/order_service.dart';

class OrderProvider with ChangeNotifier {
  final OrderService _orderService = OrderService();
  List<Order> _orders = [];
  bool _isLoading = false;
  String? _error;

  List<Order> get orders => [..._orders];
  bool get isLoading => _isLoading;
  String? get error => _error;

  Future<void> fetchAndSetOrders() async {
    _isLoading = true;
    _error = null;
    notifyListeners();

    try {
      _orders = await _orderService.getMyOrders();
      _orders.sort((a, b) => b.orderDate!.compareTo(a.orderDate!));
    } catch (e) {
      _error = e.toString().replaceFirst('Exception: ', '');
    } finally {
      _isLoading = false;
      notifyListeners();
    }
  }

  Future<void> addOrder(List<CartItem> cartProducts) async {
    try {
      await _orderService.createOrder(cartProducts);
      await fetchAndSetOrders();
    } catch (e) {
      rethrow;
    }
  }
}

class OrderScreen extends StatefulWidget {
  const OrderScreen({super.key});

  @override
  State<OrderScreen> createState() => _OrderScreenState();
}

// Thêm SingleTickerProviderStateMixin để dùng cho TabController
class _OrderScreenState extends State<OrderScreen> with SingleTickerProviderStateMixin {
  TabController? _tabController;
  String _selectedStatus = 'all'; // 'all' để hiển thị tất cả

  // Định nghĩa các trạng thái và tên hiển thị
  final Map<String, String> _statusMap = {
    'Tất cả': 'all',
    'Chờ xử lý': 'pending',
    'Đang giao': 'delivering',
    'Hoàn thành': 'completed',
    'Đã hủy': 'cancelled',
  };

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: _statusMap.length, vsync: this);
    _tabController!.addListener(() {
      if (!_tabController!.indexIsChanging) {
        setState(() {
          _selectedStatus = _statusMap.values.elementAt(_tabController!.index);
        });
      }
    });

    Future.microtask(() {
      Provider.of<OrderProvider>(context, listen: false).fetchAndSetOrders();
    });
  }

  @override
  void dispose() {
    _tabController?.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Lịch sử Đơn hàng'),
        automaticallyImplyLeading: false,
        // Thêm TabBar vào dưới AppBar
        bottom: PreferredSize(
          preferredSize: const Size.fromHeight(kToolbarHeight),
          child: TabBar(
            controller: _tabController,
            isScrollable: true,
            tabs: _statusMap.keys.map((String key) => Tab(text: key)).toList(),
            labelColor: Theme.of(context).colorScheme.primary,
            unselectedLabelColor: Colors.grey,
          ),
        ),
      ),
      body: Consumer<OrderProvider>(
        builder: (ctx, orderData, child) {
          if (orderData.isLoading && orderData.orders.isEmpty) {
            return const Center(child: CircularProgressIndicator());
          }

          if (orderData.error != null) {
            return Center(
              child: Text('Đã xảy ra lỗi: ${orderData.error}'),
            );
          }

          // Lọc danh sách đơn hàng dựa trên trạng thái đã chọn
          final filteredOrders = _selectedStatus == 'all'
              ? orderData.orders
              : orderData.orders
                  .where((order) =>
                      order.status?.toLowerCase() == _selectedStatus)
                  .toList();

          if (filteredOrders.isEmpty) {
            return child!; // Hiển thị widget Không có đơn hàng
          }

          return RefreshIndicator(
            onRefresh: () => orderData.fetchAndSetOrders(),
            child: ListView.builder(
              itemCount: filteredOrders.length,
              itemBuilder: (ctx, i) => OrderItemCard(order: filteredOrders[i]),
            ),
          );
        },
        child: const Center(
          child: Text(
            'Không có đơn hàng nào trong mục này.',
            style: TextStyle(fontSize: 16, color: Colors.grey),
          ),
        ),
      ),
    );
  }
}

// Widget để hiển thị một item đơn hàng
class OrderItemCard extends StatefulWidget {
  final Order order;

  const OrderItemCard({super.key, required this.order});

  @override
  State<OrderItemCard> createState() => _OrderItemCardState();
}

class _OrderItemCardState extends State<OrderItemCard> {
  bool _expanded = false;

  // Hàm trợ giúp tạo Chip trạng thái
  Widget _buildStatusChip(String status) {
    Color backgroundColor;
    String label;
    IconData icon;

    switch (status.toLowerCase()) {
      case 'pending':
        backgroundColor = Colors.orange.shade100;
        label = 'Chờ xử lý';
        icon = Icons.hourglass_empty;
        break;
      case 'delivering':
        backgroundColor = Colors.cyan.shade100;
        label = 'Đang giao';
        icon = Icons.local_shipping;
        break;
      case 'completed':
        backgroundColor = Colors.green.shade100;
        label = 'Hoàn thành';
        icon = Icons.check_circle;
        break;
      case 'cancelled':
        backgroundColor = Colors.red.shade100;
        label = 'Đã hủy';
        icon = Icons.cancel;
        break;
      default:
        backgroundColor = Colors.grey.shade200;
        label = 'Không rõ';
        icon = Icons.info_outline;
    }

    return Chip(
      avatar: Icon(icon, color: backgroundColor.computeLuminance() > 0.5 ? Colors.black87 : Colors.white, size: 16),
      label: Text(label, style: const TextStyle(fontWeight: FontWeight.bold)),
      backgroundColor: backgroundColor,
      padding: const EdgeInsets.symmetric(horizontal: 8.0, vertical: 2.0),
      labelPadding: const EdgeInsets.only(left: 4.0),
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(8),
        side: BorderSide(color: backgroundColor),
      ),
    );
  }


  @override
  Widget build(BuildContext context) {
    final formatter = NumberFormat('#,###', 'vi_VN');

    return Card(
      margin: const EdgeInsets.all(10),
      child: Column(
        children: [
          ListTile(
            title: Text(
              'Đơn hàng #${widget.order.orderID}',
              style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 16),
            ),
            subtitle: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const SizedBox(height: 4),
                Text(
                  'Ngày đặt: ${DateFormat('dd/MM/yyyy HH:mm').format(widget.order.orderDate!)}',
                ),
                const SizedBox(height: 4),
                Text(
                  'Tổng tiền: ${formatter.format(widget.order.totalAmount)} đ',
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
                const SizedBox(height: 8),
                // Sử dụng toán tử ?? để cung cấp giá trị mặc định
                _buildStatusChip(widget.order.status ?? 'unknown'),
              ],
            ),
            trailing: IconButton(
              icon: Icon(_expanded ? Icons.expand_less : Icons.expand_more),
              onPressed: () {
                setState(() {
                  _expanded = !_expanded;
                });
              },
            ),
          ),
          if (_expanded)
            AnimatedContainer(
              duration: const Duration(milliseconds: 300),
              padding: const EdgeInsets.symmetric(horizontal: 15, vertical: 4),
              height: _expanded ? (widget.order.orderDetails.length * 75.0).clamp(0, 225).toDouble() : 0,
              child: ListView(
                children: widget.order.orderDetails.map((detail) {
                  final product = detail.product;
                  if (product == null) return const SizedBox.shrink();

                  return Padding(
                    padding: const EdgeInsets.symmetric(vertical: 8.0),
                    child: Row(
                      children: [
                        SizedBox(
                          width: 60,
                          height: 60,
                          child: ClipRRect(
                            borderRadius: BorderRadius.circular(8.0),
                            child: (product.imageUrl != null &&
                                product.imageUrl!.isNotEmpty)
                                ? Image.network(
                              product.imageUrl!,
                              fit: BoxFit.cover,
                              errorBuilder: (ctx, error, stackTrace) =>
                              const Icon(Icons.broken_image,
                                  color: Colors.grey),
                            )
                                : const Icon(Icons.image_not_supported,
                                color: Colors.grey),
                          ),
                        ),
                        const SizedBox(width: 15),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: [
                              Text(
                                product.productName,
                                style: const TextStyle(
                                    fontWeight: FontWeight.bold),
                                overflow: TextOverflow.ellipsis,
                              ),
                              const SizedBox(height: 4),
                              Text(
                                '${detail.quantity}x ${formatter.format(detail.unitPrice)} đ',
                                style: const TextStyle(color: Colors.grey),
                              )
                            ],
                          ),
                        ),
                      ],
                    ),
                  );
                }).toList(),
              ),
            )
        ],
      ),
    );
  }
}