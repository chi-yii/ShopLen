using KitaShop.Data;
using KitaShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class ReturnRequestController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IWebHostEnvironment _env;

        public ReturnRequestController(KitaShopContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        private decimal CalculateMaxRefundAmount(Order order)
        {
            // Không hoàn phí vận chuyển, chỉ hoàn tiền hàng sau giảm giá.
            var maxRefund = order.SubTotal - order.DiscountAmount;

            if (maxRefund < 0)
            {
                maxRefund = 0;
            }

            return maxRefund;
        }

        private void PrepareCreateViewBag(Order order)
        {
            ViewBag.Order = order;
            ViewBag.MaxRefundAmount = CalculateMaxRefundAmount(order);
        }

        [HttpGet]
        public async Task<IActionResult> Create(int orderId)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để gửi yêu cầu đổi trả.";
                return RedirectToAction("Login", "Account");
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(x => x.Id == orderId && x.UserId == userId.Value);

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("MyOrders", "Order");
            }

            if (order.OrderStatus != "Hoàn thành" && order.OrderStatus != "Completed")
            {
                TempData["Error"] = "Chỉ đơn hàng đã hoàn thành mới được gửi yêu cầu đổi trả.";
                return RedirectToAction("Detail", "Order", new { id = orderId });
            }

            var existed = await _context.ReturnRequests
                .AnyAsync(x =>
                    x.OrderId == orderId &&
                    x.UserId == userId.Value &&
                    x.Status != "Từ chối");

            if (existed)
            {
                TempData["Error"] = "Đơn hàng này đã có yêu cầu đổi trả đang xử lý.";
                return RedirectToAction("Detail", "Order", new { id = orderId });
            }

            var maxRefundAmount = CalculateMaxRefundAmount(order);

            PrepareCreateViewBag(order);

            return View(new ReturnRequest
            {
                OrderId = orderId,
                UserId = userId.Value,
                RequestType = "",
                RefundAmount = maxRefundAmount
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReturnRequest model, IFormFile? proofImage)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để gửi yêu cầu đổi trả.";
                return RedirectToAction("Login", "Account");
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(x => x.Id == model.OrderId && x.UserId == userId.Value);

            if (order == null)
            {
                TempData["Error"] = "Không tìm thấy đơn hàng.";
                return RedirectToAction("MyOrders", "Order");
            }

            if (order.OrderStatus != "Hoàn thành" && order.OrderStatus != "Completed")
            {
                TempData["Error"] = "Chỉ đơn hàng đã hoàn thành mới được gửi yêu cầu đổi trả.";
                return RedirectToAction("Detail", "Order", new { id = model.OrderId });
            }

            var existed = await _context.ReturnRequests
                .AnyAsync(x =>
                    x.OrderId == model.OrderId &&
                    x.UserId == userId.Value &&
                    x.Status != "Từ chối");

            if (existed)
            {
                TempData["Error"] = "Đơn hàng này đã có yêu cầu đổi trả đang xử lý.";
                return RedirectToAction("Detail", "Order", new { id = model.OrderId });
            }

            var allowedRequestTypes = new[]
            {
                "Đổi hàng",
                "Hoàn tiền"
            };

            if (string.IsNullOrWhiteSpace(model.RequestType) ||
                !allowedRequestTypes.Contains(model.RequestType))
            {
                PrepareCreateViewBag(order);
                TempData["Error"] = "Vui lòng chọn phương án hợp lệ: Đổi hàng hoặc Hoàn tiền.";
                return View(model);
            }

            if (string.IsNullOrWhiteSpace(model.Reason) ||
                string.IsNullOrWhiteSpace(model.Description))
            {
                PrepareCreateViewBag(order);
                TempData["Error"] = "Vui lòng nhập đầy đủ lý do và mô tả chi tiết.";
                return View(model);
            }

            var isRefundRequest = model.RequestType == "Hoàn tiền";
            var isExchangeRequest = model.RequestType == "Đổi hàng";

            if (isRefundRequest)
            {
                var maxRefundAmount = CalculateMaxRefundAmount(order);

                if (string.IsNullOrWhiteSpace(model.RefundBankName) ||
                    string.IsNullOrWhiteSpace(model.RefundAccountNumber) ||
                    string.IsNullOrWhiteSpace(model.RefundAccountName) ||
                    model.RefundAmount == null ||
                    model.RefundAmount <= 0)
                {
                    PrepareCreateViewBag(order);
                    TempData["Error"] = "Vui lòng nhập đầy đủ thông tin nhận hoàn tiền.";
                    return View(model);
                }

                if (model.RefundAmount > maxRefundAmount)
                {
                    PrepareCreateViewBag(order);
                    TempData["Error"] = $"Số tiền đề nghị hoàn không được vượt quá {maxRefundAmount:N0}đ.";
                    return View(model);
                }
            }

            string? imageName = null;

            if (proofImage != null && proofImage.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var extension = Path.GetExtension(proofImage.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                {
                    PrepareCreateViewBag(order);
                    TempData["Error"] = "Chỉ hỗ trợ ảnh JPG, PNG hoặc WEBP.";
                    return View(model);
                }

                var uploadFolder = Path.Combine(_env.WebRootPath, "uploads", "returns");

                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                imageName = Guid.NewGuid().ToString("N") + extension;
                var filePath = Path.Combine(uploadFolder, imageName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await proofImage.CopyToAsync(stream);
            }

            var request = new ReturnRequest
            {
                OrderId = model.OrderId,
                UserId = userId.Value,
                RequestType = model.RequestType,
                Reason = model.Reason.Trim(),
                Description = model.Description.Trim(),
                ProofImage = imageName,
                Status = "Chờ xử lý",
                CreatedDate = DateTime.Now,
                UpdatedDate = null,

                RefundStatus = isRefundRequest ? "Chưa hoàn tiền" : "Không áp dụng",
                RefundAmount = isRefundRequest ? model.RefundAmount : null,
                RefundBankName = isRefundRequest ? model.RefundBankName?.Trim() : null,
                RefundAccountNumber = isRefundRequest ? model.RefundAccountNumber?.Trim() : null,
                RefundAccountName = isRefundRequest ? model.RefundAccountName?.Trim() : null,
                RefundMethod = null,
                RefundTransactionCode = null,
                RefundDate = null,

                IsStockRestored = false,
                StockRestoredDate = null,

                ExchangeProductId = null,
                ExchangeProductVariantId = null,
                ExchangeProductName = null,
                ExchangeSelectedColor = null,
                ExchangeSelectedWeight = null,
                ExchangeSelectedDimension = null,
                ExchangeQuantity = null,
                ExchangePriceDifference = null,
                ExchangeNote = isExchangeRequest ? model.Description.Trim() : null,
                IsExchangeStockProcessed = false,
                ExchangeProcessedDate = null
            };

            _context.ReturnRequests.Add(request);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã gửi yêu cầu. Shop sẽ xử lý trong thời gian sớm nhất.";
            return RedirectToAction("Detail", "Order", new { id = model.OrderId });
        }

        [HttpGet]
        public async Task<IActionResult> MyRequests()
        {
            var userId = GetCurrentUserId();

            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập.";
                return RedirectToAction("Login", "Account");
            }

            var requests = await _context.ReturnRequests
                .Include(x => x.Order)
                .Where(x => x.UserId == userId.Value)
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            return View(requests);
        }
    }
}