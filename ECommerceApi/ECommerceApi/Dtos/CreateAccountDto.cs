namespace ECommerceApi.Dtos
{
    public class CreateAccountDto
    {
        public string Username { get; set; }
        public string Password { get; set; } // Nhận mật khẩu dạng text
        public string FullName { get; set; }
        public string Email { get; set; }
        public int? RoleID { get; set; }
        public bool IsActive { get; set; }
    }
}
