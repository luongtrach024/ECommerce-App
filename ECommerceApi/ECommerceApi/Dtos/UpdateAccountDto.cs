namespace ECommerceApi.Dtos
{
    public class UpdateAccountDto
    {
        public int AccountID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public int RoleID { get; set; }
        public bool IsActive { get; set; }
        // Cho phép gửi mật khẩu mới, có thể là null hoặc rỗng nếu không muốn thay đổi
        public string? Password { get; set; }
    }
}