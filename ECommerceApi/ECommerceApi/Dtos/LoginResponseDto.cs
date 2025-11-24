using ECommerceApi.Models;

namespace ECommerceApi.Dtos
{
    public class LoginResponseDto
    {
        public string Token { get; set; }
        public Account Account { get; set; }
    }
}
