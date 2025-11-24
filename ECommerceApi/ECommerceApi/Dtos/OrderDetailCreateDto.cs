namespace ECommerceApi.Dtos
{
    public class OrderDetailCreateDto
    {
        public int ProductID { get; set; }
        public int Quantity { get; set; }
        public double UnitPrice { get; set; }
    }
}
