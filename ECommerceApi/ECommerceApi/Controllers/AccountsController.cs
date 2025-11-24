using ECommerceApi.Data;
using ECommerceApi.Dtos;
using ECommerceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace ECommerceApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountsController : ControllerBase
    {
        private readonly EDbContext _context;
        private readonly IConfiguration _configuration;

        public AccountsController(EDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // === THÊM PHƯƠNG THỨC MỚI NÀY VÀO CONTROLLER CỦA BẠN ===
        [HttpGet("info")]
        [Authorize] // Yêu cầu người dùng phải được xác thực (đã đăng nhập)
        public async Task<ActionResult<Account>> GetAccountInfo()
        {
            // Lấy username từ claim của JWT token
            var username = User.Identity?.Name;

            if (string.IsNullOrEmpty(username))
            {
                return Unauthorized("Token không hợp lệ.");
            }

            // Tìm tài khoản trong database dựa trên username
            var account = await _context.Accounts
                                        .Include(a => a.Role)
                                        .FirstOrDefaultAsync(a => a.Username == username);

            if (account == null)
            {
                return NotFound("Không tìm thấy tài khoản.");
            }

            // Trả về thông tin tài khoản (không bao gồm mật khẩu)
            return Ok(account);
        }
        // =========================================================


        // GET: api/Accounts
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<Account>>> GetAccounts()
        {
            return await _context.Accounts.Include(a => a.Role).ToListAsync();
        }

        // GET: api/Accounts/5
        [HttpGet("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Account>> GetAccount(int id)
        {
            var account = await _context.Accounts.Include(a => a.Role).FirstOrDefaultAsync(a => a.AccountID == id);
            if (account == null) return NotFound();
            return account;
        }

        // POST: api/Accounts
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<Account>> CreateAccount(CreateAccountDto accountDto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (await _context.Accounts.AnyAsync(x => x.Username == accountDto.Username))
            {
                return BadRequest("Username đã tồn tại.");
            }

            var account = new Account
            {
                Username = accountDto.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(accountDto.Password),
                FullName = accountDto.FullName,
                Email = accountDto.Email,
                RoleID = accountDto.RoleID ?? default,
                IsActive = accountDto.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            var createdAccount = await _context.Accounts.Include(a => a.Role).FirstOrDefaultAsync(a => a.AccountID == account.AccountID);
            return CreatedAtAction(nameof(GetAccount), new { id = createdAccount.AccountID }, createdAccount);
        }

        // PUT: api/Accounts/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateAccount(int id, UpdateAccountDto accountDto)
        {
            if (id != accountDto.AccountID)
            {
                return BadRequest("ID không khớp.");
            }

            // 1. Lấy tài khoản hiện có từ database
            var accountToUpdate = await _context.Accounts.FindAsync(id);
            if (accountToUpdate == null)
            {
                return NotFound("Không tìm thấy tài khoản.");
            }

            // 2. Cập nhật các trường thông tin cơ bản
            accountToUpdate.FullName = accountDto.FullName;
            accountToUpdate.Email = accountDto.Email;
            accountToUpdate.RoleID = accountDto.RoleID;
            accountToUpdate.IsActive = accountDto.IsActive;

            // 3. Chỉ cập nhật mật khẩu nếu có mật khẩu mới được cung cấp
            if (!string.IsNullOrEmpty(accountDto.Password))
            {
                // (Tùy chọn) Thêm kiểm tra độ dài/độ phức tạp của mật khẩu ở đây nếu cần
                accountToUpdate.PasswordHash = BCrypt.Net.BCrypt.HashPassword(accountDto.Password);
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Accounts.Any(e => e.AccountID == id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent(); // Thành công, không có nội dung trả về
        }

        // DELETE: api/Accounts/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteAccount(int id)
        {
            var account = await _context.Accounts.FindAsync(id);
            if (account == null)
            {
                return NotFound();
            }

            try
            {
                _context.Accounts.Remove(account);
                await _context.SaveChangesAsync();
                return NoContent(); // Xóa thành công
            }
            catch (DbUpdateException)
            {
                // Trả về lỗi 409 Conflict nếu có dữ liệu liên quan
                return Conflict("Không thể xóa tài khoản này vì đã có dữ liệu liên quan.");
            }
        }

        // POST: api/Accounts/login
        [HttpPost("login")]
        //public async Task<IActionResult> Login([FromBody] LoginModel model)
        //{
        //    var account = await _context.Accounts.Include(a => a.Role).FirstOrDefaultAsync(a => a.Username == model.Username);
        //    if (account == null || !BCrypt.Net.BCrypt.Verify(model.Password, account.PasswordHash))
        //    {
        //        return Unauthorized("Tài khoản hoặc mật khẩu không đúng.");
        //    }

        //    var token = GenerateJwtToken(account);
        //    return Ok(new { Token = token });
        //}
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginModel model)
        {
            var account = await _context.Accounts
                                        .Include(a => a.Role) // Đảm bảo load cả thông tin Role
                                        .FirstOrDefaultAsync(a => a.Username == model.Username);

            if (account == null || !BCrypt.Net.BCrypt.Verify(model.Password, account.PasswordHash))
            {
                return Unauthorized("Tài khoản hoặc mật khẩu không đúng.");
            }

            var token = GenerateJwtToken(account);

            // Trả về đối tượng chứa cả Token và Account
            return Ok(new LoginResponseDto
            {
                Token = token,
                Account = account
            });
        }

        [AllowAnonymous] // Cho phép bất kỳ ai cũng có thể gọi endpoint này
        [HttpPost("register")]
        public async Task<ActionResult<LoginResponseDto>> Register(RegisterDto registerDto)
        {
            if (await _context.Accounts.AnyAsync(x => x.Username.ToLower() == registerDto.Username.ToLower()))
            {
                return BadRequest("Tên đăng nhập đã tồn tại.");
            }

            if (await _context.Accounts.AnyAsync(x => x.Email.ToLower() == registerDto.Email.ToLower()))
            {
                return BadRequest("Email này đã được sử dụng.");
            }

            // Tìm vai trò mặc định cho người dùng mới, ví dụ: "User"
            var defaultRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "User");
            if (defaultRole == null)
            {
                // Xử lý trường hợp không tìm thấy vai trò mặc định
                return StatusCode(500, "Lỗi cấu hình hệ thống: không tìm thấy vai trò mặc định.");
            }

            var account = new Account
            {
                Username = registerDto.Username.ToLower(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
                FullName = registerDto.FullName,
                Email = registerDto.Email,
                RoleID = defaultRole.RoleID, // Gán vai trò mặc định
                IsActive = true, // Kích hoạt tài khoản ngay lập tức
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            // Tạo token cho tài khoản vừa tạo bằng phương thức đã có
            var token = GenerateJwtToken(account);

            // Trả về token và thông tin tài khoản, khớp với mong đợi của Flutter
            return Ok(new LoginResponseDto
            {
                Token = token,
                Account = account // Trả về đối tượng account để Flutter có thể sử dụng
            });
        }

        [HttpPost("change-password")]
        [Authorize] // Chỉ người dùng đã đăng nhập mới có thể gọi
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto changePasswordDto)
        {
            // Lấy username từ claim của token
            var username = User.Identity?.Name;
            if (string.IsNullOrEmpty(username))
            {
                return Unauthorized("Token không hợp lệ.");
            }

            // Tìm tài khoản trong database
            var account = await _context.Accounts.FirstOrDefaultAsync(a => a.Username == username);
            if (account == null)
            {
                // Trường hợp này hiếm khi xảy ra nếu token hợp lệ
                return NotFound("Không tìm thấy tài khoản.");
            }

            // Kiểm tra mật khẩu hiện tại có đúng không
            if (!BCrypt.Net.BCrypt.Verify(changePasswordDto.CurrentPassword, account.PasswordHash))
            {
                // Trả về lỗi 400 Bad Request với thông báo cụ thể
                return BadRequest("Mật khẩu hiện tại không đúng.");
            }

            // Hash mật khẩu mới và cập nhật
            account.PasswordHash = BCrypt.Net.BCrypt.HashPassword(changePasswordDto.NewPassword);
            _context.Accounts.Update(account);
            await _context.SaveChangesAsync();

            // Trả về 204 NoContent để báo thành công
            return NoContent();
        }

        private string GenerateJwtToken(Account account)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, account.Username),
                // Thêm claim cho AccountID để có thể sử dụng sau này nếu cần
                new Claim("accountId", account.AccountID.ToString())
            };

            if (account.Role != null)
            {
                claims.Add(new Claim(ClaimTypes.Role, account.Role.RoleName));
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddDays(1),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}