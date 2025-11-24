namespace ECommerceApi.Dtos
{
    public class OrderCreateDto
    {

        public string? Status { get; set; }
        public List<OrderDetailCreateDto> OrderDetails { get; set; } = new List<OrderDetailCreateDto>();
    }

}
