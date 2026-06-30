using KitaShop.Data;
using KitaShop.Models;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class VoucherController : Controller
    {
        private readonly KitaShopContext _context;

        public VoucherController(KitaShopContext context)
        {
            _context = context;
        }

        private bool IsUser()
        {
            return HttpContext.Session.GetString("Role") == "User";
        }

        private int? GetUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        [HttpGet]
        public IActionResult Index(int page = 1)
        {
            int pageSize = 4;

            if (page < 1)
            {
                page = 1;
            }

            var query = _context.Vouchers
                .Where(x => x.IsActive
                         && x.UsedCount < x.Quantity
                         && (x.ExpiryDate == null || x.ExpiryDate >= DateTime.Now))
                .AsQueryable();

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            int totalPublicVouchers = query.Count(x => !x.RequireSaveToUse);
            int totalRequireSaveVouchers = query.Count(x => x.RequireSaveToUse);

            var vouchers = query
                .OrderBy(x => x.ExpiryDate)
                .ThenBy(x => x.Code)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var savedVoucherIds = new List<int>();
            var usedVoucherIds = new List<int>();

            var userId = GetUserId();

            if (userId != null)
            {
                savedVoucherIds = _context.UserVouchers
                    .Where(x => x.UserId == userId.Value && !x.IsUsed)
                    .Select(x => x.VoucherId)
                    .ToList();

                usedVoucherIds = _context.UserVouchers
                    .Where(x => x.UserId == userId.Value && x.IsUsed)
                    .Select(x => x.VoucherId)
                    .ToList();
            }

            ViewBag.SavedVoucherIds = savedVoucherIds;
            ViewBag.UsedVoucherIds = usedVoucherIds;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.PageSize = pageSize;

            ViewBag.TotalPublicVouchers = totalPublicVouchers;
            ViewBag.TotalRequireSaveVouchers = totalRequireSaveVouchers;

            return View(vouchers);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(int id, int page = 1)
        {
            if (!IsUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập bằng tài khoản người dùng để lưu mã.";
                return RedirectToAction("Login", "Account");
            }

            var userId = GetUserId();

            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để tiếp tục.";
                return RedirectToAction("Login", "Account");
            }

            var voucher = _context.Vouchers.FirstOrDefault(x => x.Id == id);

            if (voucher == null)
            {
                TempData["Error"] = "Không tìm thấy mã khuyến mãi.";
                return RedirectToAction(nameof(Index), new { page });
            }

            if (!voucher.IsActive)
            {
                TempData["Error"] = "Mã khuyến mãi này đang tạm ngưng.";
                return RedirectToAction(nameof(Index), new { page });
            }

            if (voucher.ExpiryDate.HasValue && voucher.ExpiryDate.Value < DateTime.Now)
            {
                TempData["Error"] = "Mã khuyến mãi này đã hết hạn.";
                return RedirectToAction(nameof(Index), new { page });
            }

            if (voucher.UsedCount >= voucher.Quantity)
            {
                TempData["Error"] = "Mã khuyến mãi này đã hết lượt sử dụng.";
                return RedirectToAction(nameof(Index), new { page });
            }

            var savedVoucher = _context.UserVouchers
                .FirstOrDefault(x => x.UserId == userId.Value && x.VoucherId == id);

            if (savedVoucher != null && !savedVoucher.IsUsed)
            {
                TempData["Error"] = "Bạn đã lưu mã này rồi.";
                return RedirectToAction(nameof(Index), new { page });
            }

            if (savedVoucher != null && savedVoucher.IsUsed)
            {
                TempData["Error"] = "Bạn đã sử dụng mã này rồi, không thể lưu lại.";
                return RedirectToAction(nameof(Index), new { page });
            }

            _context.UserVouchers.Add(new UserVoucher
            {
                UserId = userId.Value,
                VoucherId = id,
                SavedDate = DateTime.Now,
                IsUsed = false
            });

            _context.SaveChanges();

            TempData["Success"] = voucher.RequireSaveToUse
                ? "Đã lưu mã khuyến mãi. Bạn có thể áp dụng mã này khi thanh toán."
                : "Đã lưu mã khuyến mãi. Đây là mã công khai nên bạn cũng có thể nhập trực tiếp khi thanh toán.";

            return RedirectToAction(nameof(Index), new { page });
        }

        [HttpGet]
        public IActionResult MyVouchers(int page = 1)
        {
            if (!IsUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem kho mã của bạn.";
                return RedirectToAction("Login", "Account");
            }

            var userId = GetUserId();

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int pageSize = 6;

            if (page < 1)
            {
                page = 1;
            }

            var query = _context.UserVouchers
                .Where(x => x.UserId == userId.Value)
                .Join(_context.Vouchers,
                    uv => uv.VoucherId,
                    v => v.Id,
                    (uv, v) => new MyVoucherItemViewModel
                    {
                        UserVoucherId = uv.Id,
                        VoucherId = v.Id,
                        Code = v.Code,
                        DiscountType = v.DiscountType,
                        DiscountValue = v.DiscountValue,
                        MinOrderValue = v.MinOrderValue,
                        MaxDiscount = v.MaxDiscount,
                        IsActive = v.IsActive,
                        ExpiryDate = v.ExpiryDate,
                        SavedDate = uv.SavedDate,
                        IsUsed = uv.IsUsed,
                        Quantity = v.Quantity,
                        UsedCount = v.UsedCount,
                        RequireSaveToUse = v.RequireSaveToUse
                    });

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var myVouchers = query
                .OrderBy(x => x.IsUsed)
                .ThenBy(x => x.ExpiryDate)
                .ThenByDescending(x => x.SavedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(myVouchers);
        }
    }
}