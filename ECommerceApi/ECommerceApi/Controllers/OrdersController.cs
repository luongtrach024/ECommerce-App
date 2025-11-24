using ECommerceApi.Data;
using ECommerceApi.Dtos;
using ECommerceApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using ECommerceApi.Services;
using System.Text;

namespace ECommerceApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly EDbContext _context;
        private readonly IEmailService _emailService;

        public OrdersController(EDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // GET: api/Orders
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Order>>> GetOrders()
        {
            return await _context.Orders
                .Include(o => o.Account)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product) // Sửa: Bỏ ép kiểu không cần thiết
                .ToListAsync();
        }

        // GET: api/Orders/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Order>> GetOrder(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Account)
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product) // Sửa: Bỏ ép kiểu không cần thiết
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
            {
                return NotFound();
            }

            return order;
        }

        // POST: api/Orders
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<Order>> CreateOrder(OrderCreateDto orderDto)
        {
            // 1. Lấy AccountID từ token (đã sửa để dùng "accountId")
            var accountIdString = User.FindFirstValue("accountId");
            if (string.IsNullOrEmpty(accountIdString))
            {
                return Unauthorized("Token không hợp lệ hoặc không tìm thấy AccountID.");
            }

            // 2. THÊM ĐOẠN MÃ NÀY VÀO ĐÂY
            // Chuyển đổi chuỗi ID thành số một cách an toàn
            if (!int.TryParse(accountIdString, out var accountId))
            {
                return BadRequest("Định dạng ID người dùng trong token không hợp lệ.");
            }

            // Lấy thông tin tài khoản, bao gồm cả email
            var userAccount = await _context.Accounts.FindAsync(accountId);
            if (userAccount == null)
            {
                return NotFound("Không tìm thấy tài khoản người dùng.");
            }

            // Tạo đối tượng Order từ DTO
            var order = new Order
            {
                AccountID = accountId,
                OrderDate = DateTime.UtcNow,
                Status = orderDto.Status ?? "Completed",
                OrderDetails = new List<OrderDetail>()
            };

            decimal totalAmount = 0;

            // Xử lý từng chi tiết đơn hàng
            foreach (var detailDto in orderDto.OrderDetails)
            {
                var product = await _context.Products.FindAsync(detailDto.ProductID);
                if (product == null)
                {
                    return BadRequest($"Sản phẩm với ID {detailDto.ProductID} không tồn tại.");
                }

                var orderDetail = new OrderDetail
                {
                    ProductID = detailDto.ProductID,
                    Quantity = detailDto.Quantity,
                    UnitPrice = product.Price
                };
                order.OrderDetails.Add(orderDetail);
                totalAmount += orderDetail.Quantity * orderDetail.UnitPrice;
            }

            order.TotalAmount = totalAmount;

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // --- 3. GỌI DỊCH VỤ GỬI EMAIL SAU KHI LƯU ĐƠN HÀNG ---
            try
            {
                string subject = $"Xác nhận đơn hàng #{order.OrderID}";

                // Tạo danh sách các sản phẩm trong đơn hàng
                var productList = new StringBuilder();
                foreach (var detail in order.OrderDetails)
                {
                    productList.AppendLine($"<li>{detail.Product.ProductName} - Số lượng: {detail.Quantity} - Giá: {detail.UnitPrice:N0} đ</li>");
                }

                string htmlContent = $@"
                <h1>Cảm ơn bạn đã đặt hàng!</h1>
                <p>Chào {userAccount.FullName},</p>
                <p>Đơn hàng #{order.OrderID} của bạn đã được nhận và đang được xử lý.</p>
                <p><strong>Chi tiết đơn hàng:</strong></p>
                <ul>
                    {productList}
                </ul>
                <p><strong>Tổng cộng:</strong> {order.TotalAmount:N0} đ</p>
                <p>Chúng tôi sẽ thông báo cho bạn khi đơn hàng được vận chuyển.</p>
                <p>Cảm ơn bạn đã mua sắm!</p>";

                await _emailService.SendEmailAsync(userAccount.Email, subject, htmlContent);
            }
            catch (Exception ex)
            {
                // Ghi lại lỗi gửi email nhưng không làm cho request thất bại
                // Người dùng vẫn đặt hàng thành công dù email có thể không gửi được
                Console.WriteLine($"Lỗi gửi email xác nhận đơn hàng: {ex.Message}");
            }
            // ---------------------------------------------------------

            // Trả về kết quả kèm theo đối tượng Order đã được tạo đầy đủ
            var createdOrder = await _context.Orders
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.OrderID == order.OrderID);

            return CreatedAtAction(nameof(GetOrder), new { id = order.OrderID }, createdOrder);
        }

        // PUT: api/Orders/5
        [Authorize]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOrder(int id, OrderUpdateDto orderDto)
        {
            if (id != orderDto.OrderID)
            {
                return BadRequest("ID không khớp.");
            }

            var orderToUpdate = await _context.Orders.FindAsync(id);
            if (orderToUpdate == null)
            {
                return NotFound("Không tìm thấy đơn hàng.");
            }

            // Chỉ cập nhật trạng thái
            orderToUpdate.Status = orderDto.Status;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Orders.Any(e => e.OrderID == id))
                {
                    return NotFound();
                }
                throw;
            }

            return NoContent();
        }

        // DELETE: api/Orders/5
        [Authorize]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrder(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            _context.Orders.Remove(order);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet("my-orders")]
        [Authorize] // Chỉ người dùng đã đăng nhập mới có thể truy cập
        public async Task<ActionResult<IEnumerable<Order>>> GetMyOrders()
        {
            // Lấy AccountID từ claim của JWT token
            var accountIdString = User.FindFirstValue("accountId");
            if (string.IsNullOrEmpty(accountIdString))
            {
                // Lỗi này xảy ra nếu token không chứa claim 'accountId'
                return Unauthorized("Token không hợp lệ hoặc không chứa thông tin người dùng.");
            }

            if (!int.TryParse(accountIdString, out var accountId))
            {
                return BadRequest("Định dạng ID người dùng trong token không hợp lệ.");
            }

            // Truy vấn các đơn hàng của người dùng hiện tại
            var orders = await _context.Orders
                .Where(o => o.AccountID == accountId)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product) // Lấy cả thông tin sản phẩm trong chi tiết đơn hàng
                .OrderByDescending(o => o.OrderDate) // Sắp xếp đơn hàng mới nhất lên đầu
                .ToListAsync();

            return Ok(orders);
        }
    }
}