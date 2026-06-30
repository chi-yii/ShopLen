using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class AdminVoucherController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IActivityLogService _activityLogService;

        public AdminVoucherController(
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

        [HttpGet]
        public IActionResult Index(string? keyword)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.Vouchers.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();
                query = query.Where(x => x.Code.Contains(keyword));
            }

            var vouchers = query
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(vouchers);
        }

        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(new Voucher
            {
                DiscountType = "Percent",
                IsActive = true,
                RequireSaveToUse = false,
                Quantity = 1,
                UsedCount = 0,
                CreatedDate = DateTime.Now
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Voucher model, string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            NormalizeVoucher(model);
            ValidateVoucher(model);

            if (_context.Vouchers.Any(x => x.Code == model.Code))
            {
                ModelState.AddModelError("Code", "Mã khuyến mãi đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            model.CreatedDate = DateTime.Now;

            _context.Vouchers.Add(model);
            _context.SaveChanges();

            CreateVoucherNotifications(model);

            await _activityLogService.LogAsync(
                "Create",
                "Quản lý khuyến mãi",
                "Voucher",
                model.Id,
                $"Thêm mã khuyến mãi: {model.Code}"
            );

            TempData["Success"] = "Thêm mã khuyến mãi thành công.";
            return RedirectBack(returnUrl);
        }

        [HttpGet]
        public IActionResult Edit(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var voucher = _context.Vouchers.FirstOrDefault(x => x.Id == id);

            if (voucher == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(voucher);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Voucher model, string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var voucher = _context.Vouchers.FirstOrDefault(x => x.Id == model.Id);

            if (voucher == null)
            {
                return NotFound();
            }

            var oldCode = voucher.Code;
            var oldStatus = voucher.IsActive ? "Đang bật" : "Tạm ngưng";

            NormalizeVoucher(model);
            ValidateVoucher(model);

            if (_context.Vouchers.Any(x => x.Code == model.Code && x.Id != model.Id))
            {
                ModelState.AddModelError("Code", "Mã khuyến mãi đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            voucher.Code = model.Code;
            voucher.DiscountType = model.DiscountType;
            voucher.DiscountValue = model.DiscountValue;
            voucher.MinOrderValue = model.MinOrderValue;
            voucher.MaxDiscount = model.MaxDiscount;
            voucher.Quantity = model.Quantity;
            voucher.UsedCount = model.UsedCount;
            voucher.IsActive = model.IsActive;
            voucher.RequireSaveToUse = model.RequireSaveToUse;
            voucher.ExpiryDate = model.ExpiryDate;

            _context.SaveChanges();

            var newStatus = voucher.IsActive ? "Đang bật" : "Tạm ngưng";

            await _activityLogService.LogAsync(
                "Update",
                "Quản lý khuyến mãi",
                "Voucher",
                voucher.Id,
                $"Cập nhật mã khuyến mãi: {oldCode} → {voucher.Code}",
                $"Mã cũ: {oldCode}; Trạng thái cũ: {oldStatus}",
                $"Mã mới: {voucher.Code}; Trạng thái mới: {newStatus}"
            );

            TempData["Success"] = "Cập nhật mã khuyến mãi thành công.";
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var voucher = _context.Vouchers.FirstOrDefault(x => x.Id == id);

            if (voucher == null)
            {
                return NotFound();
            }

            var voucherCode = voucher.Code;

            bool hasOrders = _context.Orders.Any(o => o.VoucherCode == voucher.Code);
            bool hasUserVouchers = _context.UserVouchers.Any(uv => uv.VoucherId == voucher.Id);

            if (hasOrders || hasUserVouchers)
            {
                voucher.IsActive = false;

                _context.SaveChanges();

                await _activityLogService.LogAsync(
                    "Disable",
                    "Quản lý khuyến mãi",
                    "Voucher",
                    voucher.Id,
                    $"Tạm ngưng mã khuyến mãi: {voucherCode} do đã phát sinh dữ liệu liên quan"
                );

                TempData["Success"] = "Mã khuyến mãi đã phát sinh dữ liệu liên quan nên hệ thống đã tạm ngưng thay vì xóa.";
                return RedirectBack(returnUrl);
            }

            _context.Vouchers.Remove(voucher);
            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Delete",
                "Quản lý khuyến mãi",
                "Voucher",
                id,
                $"Xóa mã khuyến mãi: {voucherCode}"
            );

            TempData["Success"] = "Xóa mã khuyến mãi thành công.";
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var voucher = _context.Vouchers.FirstOrDefault(x => x.Id == id);

            if (voucher == null)
            {
                return NotFound();
            }

            var oldStatus = voucher.IsActive ? "Đang bật" : "Tạm ngưng";

            voucher.IsActive = !voucher.IsActive;
            _context.SaveChanges();

            var newStatus = voucher.IsActive ? "Đang bật" : "Tạm ngưng";

            await _activityLogService.LogAsync(
                "Toggle",
                "Quản lý khuyến mãi",
                "Voucher",
                voucher.Id,
                $"Thay đổi trạng thái mã khuyến mãi {voucher.Code}: {oldStatus} → {newStatus}",
                $"Trạng thái cũ: {oldStatus}",
                $"Trạng thái mới: {newStatus}"
            );

            TempData["Success"] = voucher.IsActive
                ? "Đã bật mã khuyến mãi."
                : "Đã tạm ngưng mã khuyến mãi.";

            return RedirectBack(returnUrl);
        }

        private void NormalizeVoucher(Voucher model)
        {
            model.Code = (model.Code ?? string.Empty).Trim().ToUpper();
            model.DiscountType = (model.DiscountType ?? string.Empty).Trim();
        }

        private void ValidateVoucher(Voucher model)
        {
            if (string.IsNullOrWhiteSpace(model.Code))
            {
                ModelState.AddModelError("Code", "Vui lòng nhập mã khuyến mãi.");
            }

            var validTypes = new[] { "Percent", "Fixed", "Ship" };

            if (string.IsNullOrWhiteSpace(model.DiscountType) || !validTypes.Contains(model.DiscountType))
            {
                ModelState.AddModelError("DiscountType", "Loại giảm giá không hợp lệ.");
            }

            if (model.DiscountValue <= 0)
            {
                ModelState.AddModelError("DiscountValue", "Giá trị giảm phải lớn hơn 0.");
            }

            if (model.DiscountType == "Percent" && model.DiscountValue > 100)
            {
                ModelState.AddModelError("DiscountValue", "Giảm theo % không được vượt quá 100.");
            }

            if (model.MinOrderValue < 0)
            {
                ModelState.AddModelError("MinOrderValue", "Đơn tối thiểu không được âm.");
            }

            if (model.MaxDiscount.HasValue && model.MaxDiscount.Value < 0)
            {
                ModelState.AddModelError("MaxDiscount", "Giảm tối đa không được âm.");
            }

            if (model.Quantity < 0)
            {
                ModelState.AddModelError("Quantity", "Số lượng không được âm.");
            }

            if (model.UsedCount < 0)
            {
                ModelState.AddModelError("UsedCount", "Số lượt đã dùng không được âm.");
            }

            if (model.UsedCount > model.Quantity)
            {
                ModelState.AddModelError("UsedCount", "Số lượt đã dùng không được lớn hơn số lượng.");
            }

            if (model.ExpiryDate.HasValue && model.ExpiryDate.Value < DateTime.Now.AddMinutes(-1))
            {
                ModelState.AddModelError("ExpiryDate", "Hạn sử dụng không hợp lệ.");
            }
        }

        private void CreateVoucherNotifications(Voucher voucher)
        {
            if (!voucher.IsActive)
            {
                return;
            }

            var subscribedEmails = _context.NewsletterSubscribers
                .Where(x => x.IsActive)
                .Select(x => x.Email.ToLower())
                .ToList();

            if (!subscribedEmails.Any())
            {
                return;
            }

            var users = _context.Users
                .Where(x => x.Role == "User"
                         && !x.IsDeleted
                         && subscribedEmails.Contains(x.Email.ToLower()))
                .ToList();

            if (!users.Any())
            {
                return;
            }

            string discountText = voucher.DiscountType switch
            {
                "Percent" => $"giảm {voucher.DiscountValue:N0}%",
                "Fixed" => $"giảm {voucher.DiscountValue:N0}₫",
                "Ship" => $"giảm phí ship {voucher.DiscountValue:N0}₫",
                _ => $"ưu đãi {voucher.DiscountValue:N0}"
            };

            string useTypeText = voucher.RequireSaveToUse
                ? " Đây là mã cần lưu vào tài khoản trước khi sử dụng."
                : " Có thể nhập mã trực tiếp khi thanh toán.";

            string message = $"Kita Shop vừa có mã mới {voucher.Code} - {discountText}. " +
                             $"Đơn tối thiểu {voucher.MinOrderValue:N0}₫." +
                             (voucher.ExpiryDate.HasValue
                                ? $" Hạn dùng đến {voucher.ExpiryDate.Value:dd/MM/yyyy HH:mm}."
                                : "") +
                             useTypeText;

            var notifications = users.Select(user => new Notification
            {
                UserId = user.Id,
                Title = "Mã khuyến mãi mới",
                Message = message,
                Link = "/Voucher",
                Type = "Voucher",
                IsRead = false,
                CreatedDate = DateTime.Now
            }).ToList();

            _context.Notifications.AddRange(notifications);
            _context.SaveChanges();
        }
    }
}