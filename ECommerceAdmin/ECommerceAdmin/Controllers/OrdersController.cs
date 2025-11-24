using Microsoft.AspNetCore.Mvc;
using ECommerceAdmin.Models;
using System.Net.Http;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
using System.Net;
using ECommerceAdmin.Helpers;

namespace ECommerceAdmin.Controllers
{
    public class OrdersController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _apiBaseUrl = "https://localhost:7133/api/Orders"; // Cấu hình URL API tại một nơi

        public OrdersController(IHttpClientFactory httpClientFactory)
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

        // GET: Orders
        public async Task<IActionResult> Index(string searchString, int? pageNumber)
        {
            ViewData["CurrentFilter"] = searchString;

            var client = GetAuthenticatedClient();
            try
            {
                var allOrders = await client.GetFromJsonAsync<List<Order>>(_apiBaseUrl);
                IEnumerable<Order> ordersToDisplay = allOrders ?? new List<Order>();

                // Lọc theo từ khóa tìm kiếm (ID đơn hàng, tên khách hàng, email, trạng thái)
                if (!string.IsNullOrEmpty(searchString))
                {
                    ordersToDisplay = ordersToDisplay.Where(o =>
                        o.OrderID.ToString().Contains(searchString) ||
                        (o.Account?.FullName.Contains(searchString, System.StringComparison.OrdinalIgnoreCase) ?? false) ||
                        (o.Account?.Email.Contains(searchString, System.StringComparison.OrdinalIgnoreCase) ?? false) ||
                        o.Status.Contains(searchString, System.StringComparison.OrdinalIgnoreCase)
                    );
                }

                // Phân trang
                int pageSize = 10;
                var paginatedList = PaginatedList<Order>.Create(ordersToDisplay.AsQueryable(), pageNumber ?? 1, pageSize);
                return View(paginatedList);
            }
            catch (HttpRequestException ex)
            {
                ViewBag.ErrorMessage = $"Không thể tải danh sách đơn hàng. Lỗi: {ex.Message}";
                return View(PaginatedList<Order>.Create(new List<Order>().AsQueryable(), 1, 1));
            }
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var client = GetAuthenticatedClient();
            var apiUrl = $"{_apiBaseUrl}/{id}";
            try
            {
                var order = await client.GetFromJsonAsync<Order>(apiUrl);
                if (order == null)
                {
                    return NotFound();
                }
                return View(order);
            }
            catch (HttpRequestException ex)
            {
                TempData["ErrorMessage"] = $"Không thể tải chi tiết đơn hàng. Lỗi: {ex.Message}";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Orders/Create
        public async Task<IActionResult> Create()
        {
            try
            {
                var client = GetAuthenticatedClient();
                var accounts = await client.GetFromJsonAsync<List<Account>>("https://localhost:7133/api/Accounts");
                var products = await client.GetFromJsonAsync<List<Product>>("https://localhost:7133/api/Products");

                ViewBag.Accounts = new SelectList(accounts, "AccountID", "FullName");
                ViewBag.Products = products;

                return View();
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
            {
                TempData["ErrorMessage"] = "Lỗi phân quyền! Bạn không có quyền truy cập dữ liệu cần thiết. Vui lòng kiểm tra lại quyền của tài khoản Admin trong API.";
                return RedirectToAction("Index");
            }
            catch (HttpRequestException ex)
            {
                TempData["ErrorMessage"] = $"Không thể tải dữ liệu cần thiết. Lỗi: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("AccountID")] Order order, List<OrderDetail> orderDetails)
        {
            // Gán các giá trị mặc định và chi tiết đơn hàng trước khi kiểm tra ModelState
            order.OrderDate = System.DateTime.Now;
            order.Status = "Pending";
            order.OrderDetails = orderDetails;

            // Xóa các lỗi liên quan đến thuộc tính điều hướng để ModelState.IsValid hoạt động chính xác
            ModelState.Remove("Account");
            ModelState.Remove("OrderDetails");

            if (ModelState.IsValid && order.OrderDetails != null && order.OrderDetails.Any())
            {
                var client = GetAuthenticatedClient();

                // Tạo một đối tượng đơn giản để gửi đi, tránh lỗi tham chiếu vòng tròn
                var orderToPost = new
                {
                    order.AccountID,
                    order.Status,
                    order.OrderDate,
                    OrderDetails = order.OrderDetails.Select(d => new {
                        d.ProductID,
                        d.Quantity,
                        d.UnitPrice
                    }).ToList()
                };

                var response = await client.PostAsJsonAsync(_apiBaseUrl, orderToPost);

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] = "Tạo đơn hàng mới thành công!";
                    return RedirectToAction(nameof(Index));
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    ModelState.AddModelError(string.Empty, $"Tạo đơn hàng thất bại: {error}");
                }
            }
            else
            {
                if (order.OrderDetails == null || !order.OrderDetails.Any())
                {
                    ModelState.AddModelError("", "Vui lòng thêm ít nhất một sản phẩm vào đơn hàng.");
                }
            }

            // Nếu thất bại, tải lại danh sách cho dropdown
            try
            {
                var client = GetAuthenticatedClient();
                var accounts = await client.GetFromJsonAsync<List<Account>>("https://localhost:7133/api/Accounts");
                var products = await client.GetFromJsonAsync<List<Product>>("https://localhost:7133/api/Products");
                ViewBag.Accounts = new SelectList(accounts, "AccountID", "FullName", order.AccountID);
                ViewBag.Products = products;
            }
            catch (HttpRequestException ex)
            {
                ModelState.AddModelError(string.Empty, $"Không thể tải lại dữ liệu trang: {ex.Message}");
            }

            return View(order);
        }

        // GET: Orders/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var client = GetAuthenticatedClient();
            var order = await client.GetFromJsonAsync<Order>($"{_apiBaseUrl}/{id}");
            if (order == null)
            {
                return NotFound();
            }
            ViewBag.StatusList = new List<string> { "Pending", "Delivering", "Completed", "Cancelled" };
            return View(order);
        }

        // POST: Orders/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("OrderID, Status")] Order orderFromForm)
        {
            if (id != orderFromForm.OrderID)
            {
                return BadRequest();
            }

            var client = GetAuthenticatedClient();

            // 1. Lấy thông tin đơn hàng đầy đủ từ API
            var existingOrder = await client.GetFromJsonAsync<Order>($"{_apiBaseUrl}/{id}");
            if (existingOrder == null)
            {
                return NotFound();
            }

            // 2. Cập nhật trạng thái mới từ form vào đối tượng đã lấy về
            existingOrder.Status = orderFromForm.Status;

            // 3. Gửi đối tượng Order đã hoàn chỉnh trở lại API
            var response = await client.PutAsJsonAsync($"{_apiBaseUrl}/{id}", existingOrder);

            if (response.IsSuccessStatusCode)
            {
                TempData["SuccessMessage"] = "Cập nhật đơn hàng thành công!";
                return RedirectToAction(nameof(Index));
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                ModelState.AddModelError(string.Empty, $"Cập nhật thất bại: {error}");
            }

            // Nếu có lỗi, tải lại dữ liệu cho view
            ViewBag.StatusList = new List<string> { "Pending", "Delivering", "Completed", "Cancelled" };
            return View(existingOrder); // Trả về đối tượng đầy đủ để view hiển thị đúng
        }

        // GET: Orders/Revenue
        public async Task<IActionResult> Revenue(DateTime? startDate, DateTime? endDate)
        {
            var client = GetAuthenticatedClient();
            try
            {
                var allOrders = await client.GetFromJsonAsync<List<Order>>(_apiBaseUrl);

                // Nếu không có ngày, mặc định là tháng hiện tại
                if (!startDate.HasValue)
                {
                    startDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                }
                if (!endDate.HasValue)
                {
                    // Lấy ngày cuối cùng của tháng hiện tại
                    endDate = startDate.Value.AddMonths(1).AddDays(-1);
                }

                // Lọc các đơn hàng đã "Hoàn thành" trong khoảng thời gian đã chọn
                var completedOrders = allOrders?
                    // SỬA LẠI ĐIỀU KIỆN LỌC Ở ĐÂY
                    .Where(o => o.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase) &&
                                o.OrderDate.Date >= startDate.Value.Date &&
                                o.OrderDate.Date <= endDate.Value.Date)
                    .ToList() ?? new List<Order>();

                var totalRevenue = completedOrders.Sum(o => o.TotalAmount);

                ViewData["TotalRevenue"] = totalRevenue;
                ViewData["NumberOfOrders"] = completedOrders.Count;
                ViewData["StartDate"] = startDate.Value.ToString("yyyy-MM-dd");
                ViewData["EndDate"] = endDate.Value.ToString("yyyy-MM-dd");

                // Trả về danh sách đơn hàng đã lọc để hiển thị chi tiết nếu cần
                return View(completedOrders.OrderByDescending(o => o.OrderDate));
            }
            catch (HttpRequestException ex)
            {
                ViewBag.ErrorMessage = $"Không thể tải dữ liệu doanh thu. Lỗi: {ex.Message}";
                return View("Revenue", new List<Order>());
            }
        }
    }
}