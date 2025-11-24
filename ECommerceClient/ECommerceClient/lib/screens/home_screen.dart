
import 'dart:async';
import 'package:flutter/material.dart';
import '../models/category.dart';
import '../models/product.dart';
import '../services/category_service.dart';
import '../services/product_service.dart';
import 'product_detail_screen.dart';
import 'order_screen.dart';
import 'account_screen.dart';
import 'cart_screen.dart';
import 'package:intl/intl.dart';

final NumberFormat _currencyFormatter = NumberFormat("#,##0", "vi_VN");

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen>
    with SingleTickerProviderStateMixin {
  final CategoryService _categoryService = CategoryService();
  final ProductService _productService = ProductService();
  final TextEditingController _searchController = TextEditingController();

  late Future<List<dynamic>> _dataFuture;
  TabController? _tabController;
  int? _selectedCategoryId;
  String _searchQuery = '';
  int _bottomNavIndex = 0;
  int _currentPage = 0;
  static const int _productsPerPage = 3;
  final PageController _bannerController = PageController();
  Timer? _bannerTimer;
  int _currentBannerPage = 0;
  final List<String> _bannerImages = [
    'https://img.tripi.vn/cdn-cgi/image/width=700,height=700/https://gcs.tripi.vn/public-tripi/tripi-feed/img/482600XxW/anh-mo-ta.png',
    'https://file.hstatic.net/200000722513/file/gearvn-build-pc-slider-right-t8.png',
    'https://file.hstatic.net/200000722513/file/gearvn-laptop-van-phong-slider-bot-t8.png',
  ];

  @override
  void initState() {
    super.initState();
    _loadData();

    _searchController.addListener(() {
      if (_searchQuery != _searchController.text) {
        setState(() {
          _searchQuery = _searchController.text;
          // reset trang về 0 khi tìm kiếm để tránh out-of-range page
          _currentPage = 0;
        });
      }
    });

    _bannerTimer = Timer.periodic(const Duration(seconds: 5), (Timer timer) {
      if (_currentBannerPage < _bannerImages.length - 1) {
        _currentBannerPage++;
      } else {
        _currentBannerPage = 0;
      }
      if (_bannerController.hasClients) {
        _bannerController.animateToPage(
          _currentBannerPage,
          duration: const Duration(milliseconds: 350),
          curve: Curves.easeIn,
        );
      }
    });
  }

  void _initTabController(List<Category> categories) {
    if (_tabController == null && categories.isNotEmpty) {
      _tabController =
          TabController(length: categories.length + 1, vsync: this);
      _tabController!.addListener(() {
        if (!_tabController!.indexIsChanging) {
          setState(() {
            if (_tabController!.index == 0) {
              _selectedCategoryId = null;
            } else {
              _selectedCategoryId =
                  categories[_tabController!.index - 1].categoryID;
            }
            // khi đổi tab, đưa page về 0 để không bị out-of-range
            _currentPage = 0;
          });
        }
      });
    }
  }

  @override
  void dispose() {
    _searchController.dispose();
    _tabController?.dispose();
    _bannerTimer?.cancel();
    _bannerController.dispose();
    super.dispose();
  }

  void _loadData() {
    _dataFuture = Future.wait([
      _categoryService.getCategories(),
      _productService.getProducts(),
    ]);
  }

  Future<void> _reloadData() async {
    setState(() {
      _loadData();
      _selectedCategoryId = null;
      _searchController.clear();
      _tabController?.dispose();
      _tabController = null;
      _currentPage = 0;
    });
  }

  @override
  Widget build(BuildContext context) {
    // Khởi tạo danh sách trang
    final List<Widget> pages = [
      _buildHomePageContent(), // Trang chủ
      const OrderScreen(), // Lịch sử
      const AccountScreen(), // Tài khoản
    ];

    return Scaffold(
      body: SafeArea(
        child: IndexedStack(
          index: _bottomNavIndex,
          children: pages,
        ),
      ),
      bottomNavigationBar: _buildBottomNavigationBar(),
    );
  }

  Widget _buildHomePageContent() {
    return FutureBuilder<List<dynamic>>(
      future: _dataFuture,
      builder: (context, snapshot) {
        if (snapshot.connectionState == ConnectionState.waiting) {
          return const Center(child: CircularProgressIndicator());
        }
        if (snapshot.hasError) {
          return Center(child: Text('Error: ${snapshot.error}'));
        }
        if (snapshot.hasData) {
          final List<Category> categories = snapshot.data![0] as List<Category>;
          final List<Product> allProducts = snapshot.data![1] as List<Product>;
          _initTabController(categories);

          List<Product> filteredByCategory = _selectedCategoryId == null
              ? allProducts
              : allProducts
              .where((p) => p.categoryID == _selectedCategoryId)
              .toList();

          final List<Product> filteredProducts = _searchQuery.isEmpty
              ? filteredByCategory
              : filteredByCategory
              .where((p) => p.productName
              .toLowerCase()
              .contains(_searchQuery.toLowerCase()))
              .toList();

          return RefreshIndicator(
            onRefresh: _reloadData,
            child: NestedScrollView(
              headerSliverBuilder:
                  (BuildContext context, bool innerBoxIsScrolled) {
                return <Widget>[
                  SliverToBoxAdapter(child: _buildSearchBar()),
                  SliverToBoxAdapter(child: _buildImageBanner()),
                  if (_tabController != null)
                    SliverToBoxAdapter(
                      child: _buildCategoryTabs(categories),
                    ),
                ];
              },
              body: _buildProductList(filteredProducts),
            ),
          );
        }
        return const Center(child: Text('Không có dữ liệu.'));
      },
    );
  }

  Widget _buildSearchBar() {
    return Padding(
      padding: const EdgeInsets.fromLTRB(16.0, 16.0, 16.0, 0),
      child: Row(
        children: [
          Expanded(
            child: TextField(
              controller: _searchController,
              decoration: InputDecoration(
                hintText: 'Tìm kiếm sản phẩm?',
                prefixIcon: const Icon(Icons.search),
                border: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(8.0),
                  borderSide: BorderSide(color: Colors.grey.shade300),
                ),
                enabledBorder: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(8.0),
                  borderSide: BorderSide(color: Colors.grey.shade300),
                ),
              ),
            ),
          ),
          const SizedBox(width: 8),
          IconButton(
            icon: const Icon(Icons.shopping_cart),
            onPressed: () {
              Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const CartScreen()),
              );
            },
          ),
        ],
      ),
    );
  }

  Widget _buildImageBanner() {
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 16.0, vertical: 10),
      child: SizedBox(
        height: 180,
        child: Stack(
          alignment: Alignment.bottomCenter,
          children: [
            PageView.builder(
              controller: _bannerController,
              itemCount: _bannerImages.length,
              onPageChanged: (int page) {
                setState(() {
                  _currentBannerPage = page;
                });
              },
              itemBuilder: (context, index) {
                return Card(
                  clipBehavior: Clip.antiAlias,
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(12.0),
                  ),
                  child: Image.network(
                    _bannerImages[index],
                    fit: BoxFit.cover,
                    errorBuilder: (context, error, stackTrace) =>
                    const Icon(Icons.broken_image, size: 50),
                  ),
                );
              },
            ),
            Positioned(
              bottom: 10.0,
              child: Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: List.generate(_bannerImages.length, (index) {
                  return Container(
                    width: 8.0,
                    height: 8.0,
                    margin: const EdgeInsets.symmetric(horizontal: 4.0),
                    decoration: BoxDecoration(
                      shape: BoxShape.circle,
                      color: _currentBannerPage == index
                          ? Colors.white
                          : Colors.white.withOpacity(0.5),
                    ),
                  );
                }),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildCategoryTabs(List<Category> categories) {
    final List<Tab> tabs = [
      const Tab(text: 'TẤT CẢ'),
      ...categories
          .map((category) => Tab(text: category.categoryName.toUpperCase()))
          .toList(),
    ];

    return TabBar(
      controller: _tabController,
      isScrollable: true,
      labelColor: Colors.teal,
      unselectedLabelColor: Colors.grey,
      indicatorColor: Colors.teal,
      tabs: tabs,
    );
  }

  Widget _buildProductList(List<Product> products) {
    const String apiBaseUrl = 'http://10.0.2.2:5139';
    final int startIndex = _currentPage * _productsPerPage;
    final int endIndex =
    (startIndex + _productsPerPage > products.length)
        ? products.length
        : startIndex + _productsPerPage;

    // đảm bảo startIndex không vượt quá products.length
    if (startIndex >= products.length) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(20.0),
          child: Text('Không có sản phẩm trên trang này.'),
        ),
      );
    }

    final List<Product> pageProducts = products.sublist(startIndex, endIndex);
    final int totalPages = (products.length / _productsPerPage).ceil();

    if (products.isEmpty) {
      return const Center(
        child: Padding(
          padding: EdgeInsets.all(20.0),
          child: Text('Không tìm thấy sản phẩm nào.'),
        ),
      );
    }

    return Column(
      children: [
        Expanded(
          child: ListView.builder(
            padding: const EdgeInsets.all(16.0),
            itemCount: pageProducts.length,
            itemBuilder: (context, index) {
              final product = pageProducts[index];
              String? fullImageUrl;

              if (product.imageUrl != null && product.imageUrl!.isNotEmpty) {
                final imageUrl = product.imageUrl!;
                if (imageUrl.startsWith('http://') ||
                    imageUrl.startsWith('https://')) {
                  fullImageUrl = imageUrl;
                } else {
                  final relativePath = imageUrl.startsWith('/')
                      ? imageUrl.substring(1)
                      : imageUrl;
                  fullImageUrl = '$apiBaseUrl/$relativePath';
                }
              }

              final productForDetail = product.copyWith(imageUrl: fullImageUrl);

              return Card(
                margin: const EdgeInsets.only(bottom: 16.0),
                elevation: 2,
                child: ListTile(
                  onTap: () {
                    Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (context) =>
                            ProductDetailScreen(product: productForDetail),
                      ),
                    );
                  },
                  leading: SizedBox(
                    width: 70,
                    height: 70,
                    child: ClipRRect(
                      borderRadius: BorderRadius.circular(8.0),
                      child: (fullImageUrl != null)
                          ? Image.network(
                        fullImageUrl,
                        fit: BoxFit.cover,
                        loadingBuilder: (context, child, loadingProgress) {
                          if (loadingProgress == null) return child;
                          return const Center(
                              child: CircularProgressIndicator());
                        },
                        errorBuilder: (context, error, stackTrace) {
                          debugPrint(
                              'Image Error: $error for URL: $fullImageUrl');
                          return const Icon(Icons.broken_image, size: 50);
                        },
                      )
                          : Container(
                        color: Colors.grey[200],
                        child:
                        const Icon(Icons.image_not_supported, size: 50),
                      ),
                    ),
                  ),
                  // Tiêu đề giới hạn 2 dòng, nếu quá sẽ hiện "..."
                  title: Text(
                    product.productName,
                    style: const TextStyle(fontWeight: FontWeight.bold),
                    maxLines: 2,
                    overflow: TextOverflow.ellipsis,
                  ),
                  subtitle: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(product.description,
                          maxLines: 1, overflow: TextOverflow.ellipsis),
                      const SizedBox(height: 4),
                      Row(
                        mainAxisSize: MainAxisSize.min,
                        children: const [
                          Icon(Icons.star, color: Colors.amber, size: 16),
                          SizedBox(width: 4),
                          Text("4.5"),
                        ],
                      )
                    ],
                  ),
                  trailing: Text(
                    '${_currencyFormatter.format(product.price)} VND',
                    style: TextStyle(
                      color: Theme.of(context).primaryColor,
                      fontWeight: FontWeight.bold,
                      fontSize: 16,
                    ),
                  ),
                ),
              );
            },
          ),
        ),
        Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            ElevatedButton(
              onPressed: _currentPage > 0
                  ? () => setState(() {
                _currentPage--;
              })
                  : null,
              child: const Text('Trước'),
            ),
            const SizedBox(width: 16),
            Text('${_currentPage + 1} / $totalPages'),
            const SizedBox(width: 16),
            ElevatedButton(
              onPressed: _currentPage < totalPages - 1
                  ? () => setState(() {
                _currentPage++;
              })
                  : null,
              child: const Text('Sau'),
            ),
          ],
        ),
        const SizedBox(height: 16),
      ],
    );
  }

  BottomNavigationBar _buildBottomNavigationBar() {
    return BottomNavigationBar(
      currentIndex: _bottomNavIndex,
      onTap: (index) {
        setState(() {
          _bottomNavIndex = index;
        });
      },
      items: const [
        BottomNavigationBarItem(
          icon: Icon(Icons.home),
          label: 'Trang chủ',
        ),
        BottomNavigationBarItem(
          icon: Icon(Icons.history),
          label: 'Lịch sử',
        ),
        BottomNavigationBarItem(
          icon: Icon(Icons.person),
          label: 'Tài khoản',
        ),
      ],
    );
  }
}
