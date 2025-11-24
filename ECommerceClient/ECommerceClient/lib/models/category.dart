
class Category {
  final int categoryID;
  final String categoryName;
  final String description;

  Category({
    required this.categoryID,
    required this.categoryName,
    required this.description,
  });

  // Factory constructor để tạo một Category từ JSON
  factory Category.fromJson(Map<String, dynamic> json) {
    return Category(
      categoryID: json['categoryID'],
      categoryName: json['categoryName'],
      description: json['description'],
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'categoryID': categoryID,
      'categoryName': categoryName,
      'description': description,
    };
  }
}