using Microsoft.AspNetCore.Mvc;
using ECommerceAdmin.Models;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
using ECommerceAdmin.Helpers; // Thêm using cho PaginatedList
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ECommerceAdmin.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AccountController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private void AddAuthorizationHeader(HttpClient client)
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            return client;
        }

        // GET: Account
        public async Task<IActionResult> Index(string searchString, int? pageNumber)
        {
            ViewData["CurrentFilter"] = searchString;

            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var response = await client.GetAsync("https://localhost:7133/api/Accounts");

            if (response.IsSuccessStatusCode)
            {
                var allAccounts = await response.Content.ReadFromJsonAsync<List<Account>>();
                IEnumerable<Account> accountsToDisplay = allAccounts ?? new List<Account>();

                // Lọc theo từ khóa tìm kiếm
                if (!string.IsNullOrEmpty(searchString))
                {
                    accountsToDisplay = accountsToDisplay.Where(a =>
                        a.Username.Contains(searchString, System.StringComparison.OrdinalIgnoreCase) ||
                        a.FullName.Contains(searchString, System.StringComparison.OrdinalIgnoreCase) ||
                        a.Email.Contains(searchString, System.StringComparison.OrdinalIgnoreCase)
                    );
                }

                // Phân trang
                int pageSize = 10;
                var paginatedList = PaginatedList<Account>.Create(accountsToDisplay.AsQueryable(), pageNumber ?? 1, pageSize);
                return View(paginatedList);
            }
            
            // Xử lý trường hợp lỗi
            ViewBag.ErrorMessage = "Không thể tải danh sách tài khoản.";
            return View(PaginatedList<Account>.Create(new List<Account>().AsQueryable(), 1, 1));
        }

        // GET: Account/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var account = await client.GetFromJsonAsync<Account>($"https://localhost:7133/api/Accounts/{id}");
            if (account == null)
            {
                return NotFound();
            }
            return View(account);
        }

        // GET: Account/Create
        public IActionResult Create()
        {
            var roles = new List<SelectListItem>
            {
                new SelectListItem { Value = "1", Text = "Admin" },
                new SelectListItem { Value = "2", Text = "User" }
            };
            ViewBag.Roles = roles;

            return View();
        }

        // POST: Account/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Account account)
        {
            if (!ModelState.IsValid) 
                return View(account);

            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var response = await client.PostAsJsonAsync("https://localhost:7133/api/Accounts", account);

            if (response.IsSuccessStatusCode)
            {
                return RedirectToAction(nameof(Index));
            }

            var errorContent = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError("", 
                $"Tạo tài khoản thất bại. Mã lỗi: {response.StatusCode}, Nội dung: {errorContent}");

            return View(account);
        }

        // GET: Account/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var client = GetAuthenticatedClient();
            var account = await client.GetFromJsonAsync<Account>($"https://localhost:7133/api/Accounts/{id}");
            if (account == null)
            {
                return NotFound();
            }

            // Tạo danh sách vai trò và gán vào ViewBag
            var roles = new List<SelectListItem>
            {
                new SelectListItem { Value = "1", Text = "Admin" },
                new SelectListItem { Value = "2", Text = "User" }
            };
            // Tạo SelectList và chọn sẵn vai trò hiện tại của tài khoản
            ViewBag.Roles = new SelectList(roles, "Value", "Text", account.RoleID);

            return View(account);
        }

        // POST: Account/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            // 1. THÊM "Username" VÀO [Bind]
            [Bind("AccountID,Username,FullName,Email,RoleID,IsActive")] Account accountFromForm,
            string NewPassword, string ConfirmPassword)
        {
            if (id != accountFromForm.AccountID)
            {
                return BadRequest();
            }

            // Xóa các lỗi xác thực không cần thiết
            ModelState.Remove("Password");
            ModelState.Remove("Role");
            ModelState.Remove("NewPassword");
            ModelState.Remove("ConfirmPassword");

            if (!string.IsNullOrEmpty(NewPassword))
            {
                if (NewPassword != ConfirmPassword)
                {
                    ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");
                }
            }

            if (ModelState.IsValid)
            {
                // TẠO ĐỐI TƯỢNG DTO ĐỂ GỬI ĐI
                var accountToUpdateDto = new
                {
                    AccountID = accountFromForm.AccountID,
                    // 2. THÊM Username VÀO ĐỐI TƯỢNG GỬI ĐI
                    Username = accountFromForm.Username,
                    FullName = accountFromForm.FullName,
                    Email = accountFromForm.Email,
                    RoleID = accountFromForm.RoleID,
                    IsActive = accountFromForm.IsActive,
                    // Gửi mật khẩu mới nếu có, nếu không sẽ là null
                    Password = string.IsNullOrEmpty(NewPassword) ? null : NewPassword
                };

                var client = GetAuthenticatedClient();
                var response = await client.PutAsJsonAsync($"https://localhost:7133/api/Accounts/{id}", accountToUpdateDto);

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] = "Cập nhật tài khoản thành công!";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    ModelState.AddModelError(string.Empty, $"Cập nhật tài khoản thất bại: {errorContent}");
                }
            }

            // Nếu có lỗi, tải lại danh sách vai trò cho dropdown
            var roles = new List<SelectListItem>
            {
                new SelectListItem { Value = "1", Text = "Admin" },
                new SelectListItem { Value = "2", Text = "User" }
            };
            ViewBag.Roles = new SelectList(roles, "Value", "Text", accountFromForm.RoleID);

            return View(accountFromForm);
        }

        // GET: Account/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var account = await client.GetFromJsonAsync<Account>($"https://localhost:7133/api/Accounts/{id}");
            if (account == null)
            {
                return NotFound();
            }
            return View(account);
        }

        // POST: Account/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var client = GetAuthenticatedClient();
            var response = await client.DeleteAsync($"https://localhost:7133/api/Accounts/{id}");

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Xóa tài khoản thành công!";
                return RedirectToAction(nameof(Index));
            }
            else
            {
                // Đọc nội dung lỗi từ API để hiển thị thông báo chi tiết hơn
                var errorContent = await response.Content.ReadAsStringAsync();
                TempData["Error"] = $"Xóa tài khoản thất bại. Lỗi từ API: {errorContent}";
                return RedirectToAction(nameof(Index));
            }
        }


        // --- Chức năng đăng nhập/đăng xuất ---
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var client = _httpClientFactory.CreateClient();
            var response = await client.PostAsJsonAsync("https://localhost:7133/api/Accounts/login", model);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResult>();
                if (result != null && !string.IsNullOrEmpty(result.Token))
                {
                    // Giải mã token để kiểm tra vai trò
                    var handler = new JwtSecurityTokenHandler();
                    var jsonToken = handler.ReadToken(result.Token) as JwtSecurityToken;
                    var roleClaim = jsonToken?.Claims.FirstOrDefault(claim => 
                        claim.Type.Equals("role", System.StringComparison.OrdinalIgnoreCase) || 
                        claim.Type.Equals(ClaimTypes.Role, System.StringComparison.OrdinalIgnoreCase));

                    // Chỉ cho phép đăng nhập nếu là Admin
                    if (roleClaim != null && roleClaim.Value.Equals("Admin", System.StringComparison.OrdinalIgnoreCase))
                    {
                        HttpContext.Session.SetString("JWToken", result.Token);
                        return RedirectToAction("Index", "Home");
                    }
                    else
                    {
                        // Nếu không phải Admin, từ chối đăng nhập
                        ModelState.AddModelError("", "Tài khoản của bạn không có quyền truy cập vào trang quản trị.");
                        return View(model);
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Không nhận được token từ API.");
                    return View(model);
                }
            }
            else
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"API Login Failed. Status: {response.StatusCode}, Content: {errorContent}");
                ModelState.AddModelError("", $" {errorContent}");
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("JWToken");
            return RedirectToAction("Login", "Account");
        }
    }

    public class LoginResult
    {
        public string Token { get; set; }
    }
}
