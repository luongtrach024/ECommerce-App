namespace ECommerceAdmin.Models
{
    public class Category
    {
        public int CategoryID { get; set; }
        public string CategoryName { get; set; }
        public string Description { get; set; }
        // Nếu bạn cần liên kết với Product, có thể thêm dòng dưới:
        // public List<Product> Products { get; set; }
    }
}
