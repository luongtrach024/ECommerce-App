using Microsoft.AspNetCore.Mvc;
using ECommerceAdmin.Models;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using System.Linq;
using ECommerceAdmin.Helpers; // Thêm using cho PaginatedList
using System.Net.Http.Headers;

namespace ECommerceAdmin.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public CategoriesController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        private HttpClient GetAuthenticatedClient()
        {
            var client = _httpClientFactory.CreateClient();
            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            return client;
        }

        public async Task<IActionResult> Index(string searchString, int? pageNumber)
        {
            ViewData["CurrentFilter"] = searchString;

            var client = GetAuthenticatedClient();
            try
            {
                var allCategories = await client.GetFromJsonAsync<List<Category>>("https://localhost:7133/api/Categories");
                IEnumerable<Category> categoriesToDisplay = allCategories ?? new List<Category>();

                // Lọc theo từ khóa tìm kiếm
                if (!string.IsNullOrEmpty(searchString))
                {
                    categoriesToDisplay = categoriesToDisplay.Where(c =>
                        c.CategoryName.Contains(searchString, System.StringComparison.OrdinalIgnoreCase) ||
                        (c.Description != null && c.Description.Contains(searchString, System.StringComparison.OrdinalIgnoreCase))
                    );
                }

                // Phân trang
                int pageSize = 10;
                var paginatedList = PaginatedList<Category>.Create(categoriesToDisplay.AsQueryable(), pageNumber ?? 1, pageSize);
                return View(paginatedList);
            }
            catch (System.Exception ex)
            {
                ViewBag.ErrorMessage = "Không thể tải danh sách danh mục. Lỗi: " + ex.Message;
                return View(PaginatedList<Category>.Create(new List<Category>().AsQueryable(), 1, 1));
            }
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category category)
        {
            if (!ModelState.IsValid)
                return View(category);

            var client = GetAuthenticatedClient();
            var response = await client.PostAsJsonAsync("https://localhost:7133/api/Categories", category);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Tạo danh mục mới thành công!";
                return RedirectToAction(nameof(Index));
            }

            var error = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError("", $"Thêm danh mục thất bại! {response.StatusCode} - {error}");
            return View(category);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var client = GetAuthenticatedClient();
            var category = await client.GetFromJsonAsync<Category>($"https://localhost:7133/api/Categories/{id}");
            if (category == null)
                return NotFound();

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Category category)
        {
            if (id != category.CategoryID)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(category);

            var client = GetAuthenticatedClient();
            var response = await client.PutAsJsonAsync($"https://localhost:7133/api/Categories/{id}", category);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Cập nhật danh mục thành công!";
                return RedirectToAction(nameof(Index));
            }

            var error = await response.Content.ReadAsStringAsync();
            ModelState.AddModelError("", $"Cập nhật danh mục thất bại! {error}");
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var client = GetAuthenticatedClient();
            var response = await client.DeleteAsync($"https://localhost:7133/api/Categories/{id}");

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Xóa danh mục thành công!";
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                TempData["Error"] = $"Xóa danh mục thất bại! {error}";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
