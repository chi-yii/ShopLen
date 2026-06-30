using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class AdminOrderController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IActivityLogService _activityLogService;

        public AdminOrderController(
            KitaShopContext context,
            IActivityLogService activityLogService)
        {
            _context = context;
            _activityLogService = activityLogService;
        }

        private bool IsAdminOrStaff()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin" || role == "Staff";
        }

        private IActionResult RedirectBack(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        private IActionResult RedirectToDetail(int id, string? returnUrl)
        {
            return RedirectToAction(nameof(Detail), new
            {
                id,
                returnUrl
            });
        }

        public IActionResult Index(string? keyword, string? orderStatus, string? paymentStatus)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.Orders.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.FullName.Contains(keyword) ||
                    x.Phone.Contains(keyword) ||
                    x.Address.Contains(keyword) ||
                    (x.TrackingNumber != null && x.TrackingNumber.Contains(keyword)) ||
                    x.Id.ToString().Contains(keyword));
            }

            if (!string.IsNullOrWhiteSpace(orderStatus))
            {
                query = query.Where(x => x.OrderStatus == orderStatus);
            }

            if (!string.IsNullOrWhiteSpace(paymentStatus))
            {
                query = query.Where(x => x.PaymentStatus == paymentStatus);
            }

            var orders = query
                .OrderByDescending(x => x.OrderDate)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.OrderStatus = orderStatus;
            ViewBag.PaymentStatus = paymentStatus;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(orders);
        }

        public IActionResult Detail(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var order = _context.Orders.FirstOrDefault(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;

            ViewBag.OrderDetails = _context.OrderDetails
                .Where(x => x.OrderId == id)
                .ToList();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string orderStatus,
            string? paymentStatus,
            string? trackingNumber,
            string? cancelReason,
            string? cancelNote,
            string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var order = _context.Orders.FirstOrDefault(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            var oldOrderStatus = order.OrderStatus;
            var oldPaymentStatus = order.PaymentStatus;
            var oldTrackingNumber = order.TrackingNumber;

            var validOrderStatuses = new[] { "Pending", "Confirmed", "Shipping", "Completed", "Cancelled" };
            var validPaymentStatuses = new[] { "Unpaid", "Paid", "Refunded" };

            if (!validOrderStatuses.Contains(orderStatus))
            {
                TempData["Error"] = "Trạng thái đơn hàng không hợp lệ.";
                return RedirectToDetail(id, returnUrl);
            }

            if (!string.IsNullOrWhiteSpace(paymentStatus) && !validPaymentStatuses.Contains(paymentStatus))
            {
                TempData["Error"] = "Trạng thái thanh toán không hợp lệ.";
                return RedirectToDetail(id, returnUrl);
            }

            if (order.OrderStatus == "Completed" && orderStatus == "Cancelled")
            {
                TempData["Error"] = "Không thể hủy đơn hàng đã hoàn thành.";
                return RedirectToDetail(id, returnUrl);
            }

            if (order.OrderStatus == "Cancelled" && orderStatus == "Cancelled")
            {
                TempData["Error"] = "Đơn hàng này đã bị hủy trước đó.";
                return RedirectToDetail(id, returnUrl);
            }

            bool isCancelAction = order.OrderStatus != "Cancelled" && orderStatus == "Cancelled";

            if (isCancelAction)
            {
                if (string.IsNullOrWhiteSpace(cancelReason))
                {
                    TempData["Error"] = "Vui lòng chọn lý do hủy đơn.";
                    return RedirectToDetail(id, returnUrl);
                }

                RestoreStockForOrder(order.Id);

                var role = HttpContext.Session.GetString("Role");

                order.CancelledBy = role switch
                {
                    "Admin" => "Admin",
                    "Staff" => "Staff",
                    _ => "Unknown"
                };

                order.CancelReason = cancelReason.Trim();
                order.CancelNote = string.IsNullOrWhiteSpace(cancelNote) ? null : cancelNote.Trim();
                order.CancelledDate = DateTime.Now;

                AddNotification(
                    order.UserId,
                    "Đơn hàng đã bị hủy",
                    $"Đơn hàng #{order.Id} đã bị hủy. Lý do: {order.CancelReason}",
                    $"/Order/Detail/{order.Id}"
                );
            }

            if (orderStatus != "Cancelled")
            {
                order.CancelledBy = null;
                order.CancelReason = null;
                order.CancelNote = null;
                order.CancelledDate = null;
            }

            order.OrderStatus = orderStatus;

            if (orderStatus == "Completed" && order.CompletedDate == null)
            {
                order.CompletedDate = DateTime.Now;
            }

            if (orderStatus != "Completed")
            {
                order.CompletedDate = null;
            }

            if (!string.IsNullOrWhiteSpace(paymentStatus))
            {
                order.PaymentStatus = paymentStatus;
            }

            order.TrackingNumber = string.IsNullOrWhiteSpace(trackingNumber)
                ? null
                : trackingNumber.Trim();

            order.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            if (isCancelAction)
            {
                await _activityLogService.LogAsync(
                    "Cancel",
                    "Quản lý đơn hàng",
                    "Order",
                    order.Id,
                    $"Hủy đơn hàng #{order.Id}. Lý do: {order.CancelReason}",
                    $"Trạng thái cũ: {oldOrderStatus}",
                    $"Trạng thái mới: {order.OrderStatus}; Lý do hủy: {order.CancelReason}; Ghi chú: {order.CancelNote}"
                );
            }
            else
            {
                await _activityLogService.LogAsync(
                    "UpdateStatus",
                    "Quản lý đơn hàng",
                    "Order",
                    order.Id,
                    $"Cập nhật đơn hàng #{order.Id}: trạng thái {oldOrderStatus} → {order.OrderStatus}, thanh toán {oldPaymentStatus} → {order.PaymentStatus}",
                    $"Trạng thái: {oldOrderStatus}; Thanh toán: {oldPaymentStatus}; Mã vận đơn: {oldTrackingNumber}",
                    $"Trạng thái: {order.OrderStatus}; Thanh toán: {order.PaymentStatus}; Mã vận đơn: {order.TrackingNumber}"
                );
            }

            TempData["Success"] = "Cập nhật đơn hàng thành công.";
            return RedirectToDetail(id, returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var order = _context.Orders.FirstOrDefault(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.OrderStatus != "Pending")
            {
                TempData["Error"] = "Chỉ có thể xác nhận đơn hàng đang chờ xử lý.";
                return RedirectBack(returnUrl);
            }

            var oldStatus = order.OrderStatus;

            order.OrderStatus = "Confirmed";
            order.UpdatedDate = DateTime.Now;

            AddNotification(
                order.UserId,
                "Đơn hàng đã được xác nhận",
                $"Đơn hàng #{order.Id} đã được shop xác nhận.",
                $"/Order/Detail/{order.Id}"
            );

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Confirm",
                "Quản lý đơn hàng",
                "Order",
                order.Id,
                $"Xác nhận đơn hàng #{order.Id}",
                $"Trạng thái cũ: {oldStatus}",
                $"Trạng thái mới: {order.OrderStatus}"
            );

            TempData["Success"] = "Đã xác nhận đơn hàng.";
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ship(
            int id,
            string shippingProvider,
            string trackingNumber,
            string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var order = _context.Orders.FirstOrDefault(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.OrderStatus != "Confirmed")
            {
                TempData["Error"] = "Chỉ có thể giao cho vận chuyển sau khi đơn đã được xác nhận.";
                return RedirectToDetail(id, returnUrl);
            }

            if (string.IsNullOrWhiteSpace(shippingProvider))
            {
                TempData["Error"] = "Vui lòng chọn đơn vị vận chuyển.";
                return RedirectToDetail(id, returnUrl);
            }

            if (string.IsNullOrWhiteSpace(trackingNumber))
            {
                TempData["Error"] = "Vui lòng nhập mã vận đơn.";
                return RedirectToDetail(id, returnUrl);
            }

            var oldStatus = order.OrderStatus;

            order.ShippingProvider = shippingProvider.Trim();
            order.TrackingNumber = trackingNumber.Trim();
            order.OrderStatus = "Shipping";
            order.ShippedDate = DateTime.Now;
            order.UpdatedDate = DateTime.Now;

            AddNotification(
                order.UserId,
                "Đơn hàng đang được giao",
                $"Đơn hàng #{order.Id} đã được giao cho đơn vị vận chuyển.",
                $"/Order/Detail/{order.Id}"
            );

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Shipping",
                "Quản lý đơn hàng",
                "Order",
                order.Id,
                $"Cập nhật giao hàng cho đơn #{order.Id}. Đơn vị vận chuyển: {order.ShippingProvider}, mã vận đơn: {order.TrackingNumber}",
                $"Trạng thái cũ: {oldStatus}",
                $"Trạng thái mới: {order.OrderStatus}; Đơn vị vận chuyển: {order.ShippingProvider}; Mã vận đơn: {order.TrackingNumber}"
            );

            TempData["Success"] = "Đã cập nhật thông tin vận chuyển.";
            return RedirectToDetail(id, returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Shipping(int id, string? returnUrl = null)
        {
            TempData["Error"] = "Vui lòng vào chi tiết đơn hàng để chọn đơn vị vận chuyển và nhập mã vận đơn.";
            return RedirectToDetail(id, returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var order = _context.Orders.FirstOrDefault(x => x.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.OrderStatus != "Shipping")
            {
                TempData["Error"] = "Chỉ có thể hoàn tất đơn hàng đang giao.";
                return RedirectBack(returnUrl);
            }

            var oldStatus = order.OrderStatus;
            var oldPaymentStatus = order.PaymentStatus;

            order.OrderStatus = "Completed";
            order.DeliveredDate = DateTime.Now;
            order.CompletedDate = DateTime.Now;
            order.UpdatedDate = DateTime.Now;

            if (order.PaymentMethod == "COD")
            {
                order.PaymentStatus = "Paid";
            }

            AddNotification(
                order.UserId,
                "Đơn hàng đã hoàn thành",
                $"Đơn hàng #{order.Id} đã được giao thành công.",
                $"/Order/Detail/{order.Id}"
            );

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Complete",
                "Quản lý đơn hàng",
                "Order",
                order.Id,
                $"Hoàn thành đơn hàng #{order.Id}. Tổng tiền: {order.TotalMoney:N0}₫",
                $"Trạng thái cũ: {oldStatus}; Thanh toán cũ: {oldPaymentStatus}",
                $"Trạng thái mới: {order.OrderStatus}; Thanh toán mới: {order.PaymentStatus}"
            );

            TempData["Success"] = "Đã hoàn thành đơn hàng.";
            return RedirectBack(returnUrl);
        }

        private void RestoreStockForOrder(int orderId)
        {
            var details = _context.OrderDetails
                .Where(x => x.OrderId == orderId)
                .ToList();

            var productIds = new HashSet<int>();

            foreach (var item in details)
            {
                productIds.Add(item.ProductId);

                ProductVariant? variant = null;

                if (item.ProductVariantId.HasValue)
                {
                    variant = _context.ProductVariants
                        .FirstOrDefault(x => x.Id == item.ProductVariantId.Value);
                }

                if (variant == null)
                {
                    variant = FindProductVariant(
                        item.ProductId,
                        item.SelectedColor,
                        item.SelectedWeight,
                        item.SelectedDimension
                    );
                }

                if (variant != null)
                {
                    variant.Stock += item.Quantity;
                    variant.UpdatedDate = DateTime.Now;
                }
                else
                {
                    var product = _context.Products.FirstOrDefault(x => x.Id == item.ProductId);

                    if (product != null)
                    {
                        product.Stock += item.Quantity;
                        product.UpdatedDate = DateTime.Now;
                    }
                }
            }

            foreach (var productId in productIds)
            {
                SyncProductStock(productId);
                SyncProductColorStock(productId);
            }
        }

        private ProductVariant? FindProductVariant(
            int productId,
            string? selectedColor,
            string? selectedWeight,
            string? selectedDimension)
        {
            string colorName = NormalizeVariantValue(selectedColor);
            string weightName = NormalizeVariantValue(selectedWeight);
            string dimensionName = NormalizeVariantValue(selectedDimension);

            return _context.ProductVariants.FirstOrDefault(x =>
                x.ProductId == productId &&
                x.IsActive &&
                x.ColorName == colorName &&
                x.WeightName == weightName &&
                x.DimensionName == dimensionName);
        }

        private void SyncProductStock(int productId)
        {
            var product = _context.Products.FirstOrDefault(x => x.Id == productId);

            if (product == null)
            {
                return;
            }

            product.Stock = _context.ProductVariants
                .Where(x => x.ProductId == productId && x.IsActive)
                .Sum(x => x.Stock);

            product.UpdatedDate = DateTime.Now;
        }

        private void SyncProductColorStock(int productId)
        {
            var colors = _context.ProductColors
                .Where(x => x.ProductId == productId)
                .ToList();

            foreach (var color in colors)
            {
                color.ColorStock = _context.ProductVariants
                    .Where(x =>
                        x.ProductId == productId &&
                        x.ColorName == color.ColorName &&
                        x.IsActive)
                    .Sum(x => x.Stock);
            }
        }

        private string NormalizeVariantValue(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? "" : value.Trim();
        }

        private void AddNotification(int? userId, string title, string message, string? link)
        {
            if (!userId.HasValue)
            {
                return;
            }

            _context.Notifications.Add(new Notification
            {
                UserId = userId.Value,
                Title = title,
                Message = message,
                Link = link,
                Type = "Order",
                IsRead = false,
                CreatedDate = DateTime.Now
            });
        }
    }
}