
import 'package:flutter/material.dart';
import 'package:flutter_html/flutter_html.dart';
import 'package:provider/provider.dart';
import '../models/product.dart';
import '../models/cart_model.dart';
import 'package:intl/intl.dart';

class ProductDetailScreen extends StatefulWidget {
  final Product product;

  const ProductDetailScreen({super.key, required this.product});

  @override
  State<ProductDetailScreen> createState() => _ProductDetailScreenState();
}

class _ProductDetailScreenState extends State<ProductDetailScreen> {
  int _quantity = 1;

  final NumberFormat _currencyFormatter = NumberFormat("#,##0", "vi_VN");

  void _decrementQuantity() {
    if (_quantity > 1) setState(() => _quantity--);
  }

  void _incrementQuantity() {
    setState(() => _quantity++);
  }

  @override
  Widget build(BuildContext context) {
    const String apiBaseUrl = 'http://10.0.2.2:5139';
    String? fullImageUrl;

    if (widget.product.imageUrl != null &&
        widget.product.imageUrl!.isNotEmpty) {
      final imageUrl = widget.product.imageUrl!;
      if (imageUrl.startsWith('http')) {
        fullImageUrl = imageUrl;
      } else {
        final relativePath = imageUrl.startsWith('/')
            ? imageUrl.substring(1)
            : imageUrl;
        fullImageUrl = '$apiBaseUrl/$relativePath';
      }
    }

    return Scaffold(
      appBar: AppBar(title: Text(widget.product.productName)),
      body: SingleChildScrollView(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Image.network(
              fullImageUrl ?? '',
              height: 300,
              fit: BoxFit.cover,
              errorBuilder: (_, __, ___) =>
              const Icon(Icons.broken_image, size: 50),
            ),
            Padding(
              padding: const EdgeInsets.all(16.0),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    widget.product.productName,
                    style: const TextStyle(
                      fontSize: 20,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                  const Row(
                    children: [
                      Icon(Icons.star, color: Colors.amber, size: 16),
                      SizedBox(width: 4),
                      Text("4.5"),
                    ],
                  ),
                  Text(
                    '${_currencyFormatter.format(widget.product.price)} VND',
                    style: const TextStyle(color: Colors.blueAccent, fontWeight: FontWeight.bold, fontSize: 18),
                  ),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      IconButton(
                        onPressed: _decrementQuantity,
                        icon: const Icon(Icons.remove_circle_outline),
                      ),
                      Text('$_quantity', style: const TextStyle(fontSize: 18)),
                      IconButton(
                        onPressed: _incrementQuantity,
                        icon: const Icon(Icons.add_circle_outline),
                      ),
                    ],
                  ),
                  const Divider(),
                  const Text(
                    'Thông số kỹ thuật',
                    style: TextStyle(fontSize: 20, fontWeight: FontWeight.bold),
                  ),
                  // Thay thế Text bằng Html để hiển thị đúng định dạng
                  Html(data: widget.product.description ?? 'Không có mô tả'),
                ],
              ),
            ),
          ],
        ),
      ),
      bottomNavigationBar: Padding(
        padding: const EdgeInsets.all(16.0),
        child: ElevatedButton.icon(
          icon: const Icon(Icons.add_shopping_cart),
          label: const Text('Thêm vào giỏ hàng'),
          onPressed: () {
            final cart = Provider.of<CartModel>(context, listen: false);
            cart.add(widget.product, _quantity);
            ScaffoldMessenger.of(context).showSnackBar(
              SnackBar(
                content: Text(
                  'Đã thêm $_quantity x ${widget.product.productName} vào giỏ hàng!',
                ),
              ),
            );
          },
        ),
      ),
    );
  }
}