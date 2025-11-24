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
using Microsoft.AspNetCore.Hosting; 
using System.IO; 
using ECommerceAdmin.Helpers;

namespace ECommerceAdmin.Controllers
{
    public class ProductsController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IWebHostEnvironment _webHostEnvironment; // Dùng để lấy đường dẫn wwwroot

        public ProductsController(IHttpClientFactory httpClientFactory, IWebHostEnvironment webHostEnvironment)
        {
            _httpClientFactory = httpClientFactory;
            _webHostEnvironment = webHostEnvironment;
        }

        private void AddAuthorizationHeader(HttpClient client)
        {
            var token = HttpContext.Session.GetString("JWToken");
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        private async Task PopulateCategoriesDropdown(object selectedCategory = null)
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var response = await client.GetAsync("https://localhost:7133/api/Categories");
            if (response.IsSuccessStatusCode)
            {
                var categories = await response.Content.ReadFromJsonAsync<IEnumerable<Category>>();
                ViewBag.Categories = new SelectList(categories, "CategoryID", "CategoryName", selectedCategory);
            }
            else
            {
                ViewBag.Categories = new SelectList(Enumerable.Empty<SelectListItem>());
            }
        }

        // GET: Products
        public async Task<IActionResult> Index(string searchString, int? pageNumber)
        {
            ViewData["CurrentFilter"] = searchString;

            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);

            // 1. Lấy TOÀN BỘ danh sách sản phẩm từ API
            var allProducts = await client.GetFromJsonAsync<List<Product>>("https://localhost:7133/api/Products");

            if (allProducts == null)
            {
                ViewBag.ErrorMessage = "Không thể tải danh sách sản phẩm.";
                return View(PaginatedList<Product>.Create(new List<Product>(), 1, 1));
            }

            IEnumerable<Product> productsToDisplay = allProducts;

            // 2. Lọc danh sách sản phẩm dựa trên từ khóa tìm kiếm (nếu có)
            if (!string.IsNullOrEmpty(searchString))
            {
                productsToDisplay = productsToDisplay.Where(p =>
                    p.ProductName.Contains(searchString, StringComparison.OrdinalIgnoreCase) ||
                    (p.Description != null && p.Description.Contains(searchString, StringComparison.OrdinalIgnoreCase))
                );
            }

            // 3. Phân trang danh sách đã lọc
            int pageSize = 5; // Bạn có thể thay đổi số sản phẩm mỗi trang ở đây
            var paginatedList = PaginatedList<Product>.Create(productsToDisplay, pageNumber ?? 1, pageSize);

            return View(paginatedList);
        }

        // GET: Products/Create
        public async Task<IActionResult> Create()
        {
            await PopulateCategoriesDropdown();
            return View();
        }

        // POST: Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile? imageFile)
        {
            ModelState.Remove("Category");
            ModelState.Remove("ImageUrl");

            if (ModelState.IsValid)
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    // Tạo đường dẫn lưu file
                    string wwwRootPath = _webHostEnvironment.WebRootPath;
                    string uploadPath = Path.Combine(wwwRootPath, "DataFiles", "ProductsPicture");

                    // Tạo thư mục nếu chưa tồn tại
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    // Tạo tên file duy nhất để tránh trùng lặp
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                    string filePath = Path.Combine(uploadPath, fileName);

                    // Lưu file vào server
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }

                    // Gán đường dẫn web cho sản phẩm để lưu vào database
                    product.ImageUrl = "/DataFiles/ProductsPicture/" + fileName;
                }

                var client = _httpClientFactory.CreateClient();
                AddAuthorizationHeader(client);
                var response = await client.PostAsJsonAsync("https://localhost:7133/api/Products", product);

                if (response.IsSuccessStatusCode)
                {
                    return RedirectToAction(nameof(Index));
                }
                var errorContent = await response.Content.ReadAsStringAsync();
                ModelState.AddModelError("", $"Tạo sản phẩm thất bại. Lỗi: {errorContent}");
            }

            await PopulateCategoriesDropdown(product.CategoryID);
            return View(product);
        }

        // GET: Products/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var product = await client.GetFromJsonAsync<Product>($"https://localhost:7133/api/Products/{id}");
            if (product == null)
            {
                return NotFound();
            }
            await PopulateCategoriesDropdown(product.CategoryID);
            return View(product);
        }

        // POST: Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, IFormFile? imageFile)
        {
            if (id != product.ProductID) return BadRequest();

            ModelState.Remove("Category");
            ModelState.Remove("ImageUrl");

            if (ModelState.IsValid)
            {
                if (imageFile != null && imageFile.Length > 0)
                {
                    // Xử lý upload file mới (tương tự như Create)
                    string wwwRootPath = _webHostEnvironment.WebRootPath;
                    string uploadPath = Path.Combine(wwwRootPath, "DataFiles", "ProductsPicture");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    // (Tùy chọn) Xóa file ảnh cũ nếu có
                    if (!string.IsNullOrEmpty(product.ImageUrl))
                    {
                        var oldImagePath = Path.Combine(wwwRootPath, product.ImageUrl.TrimStart('/'));
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            System.IO.File.Delete(oldImagePath);
                        }
                    }

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                    string filePath = Path.Combine(uploadPath, fileName);
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }
                    product.ImageUrl = "/DataFiles/ProductsPicture/" + fileName;
                }

                var client = _httpClientFactory.CreateClient();
                AddAuthorizationHeader(client);
                var response = await client.PutAsJsonAsync($"https://localhost:7133/api/Products/{id}", product);

                if (response.IsSuccessStatusCode)
                {
                    return RedirectToAction(nameof(Index));
                }
                var errorContent = await response.Content.ReadAsStringAsync();
                ModelState.AddModelError("", $"Cập nhật sản phẩm thất bại. Lỗi: {errorContent}");
            }

            await PopulateCategoriesDropdown(product.CategoryID);
            return View(product);
        }

        // GET: Products/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var product = await client.GetFromJsonAsync<Product>($"https://localhost:7133/api/Products/{id}");
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var client = _httpClientFactory.CreateClient();
            AddAuthorizationHeader(client);
            var response = await client.DeleteAsync($"https://localhost:7133/api/Products/{id}");
            if (!response.IsSuccessStatusCode)
            {
                TempData["Error"] = "Xóa sản phẩm thất bại.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}