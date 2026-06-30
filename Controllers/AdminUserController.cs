using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class AdminUserController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IActivityLogService _activityLogService;

        public AdminUserController(
            KitaShopContext context,
            IActivityLogService activityLogService)
        {
            _context = context;
            _activityLogService = activityLogService;
        }

        private bool IsAdmin()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin";
        }

        private IActionResult RedirectBack(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Index(string? keyword, string? role, bool? isDeleted)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Username.Contains(keyword) ||
                    x.FullName.Contains(keyword) ||
                    x.Email.Contains(keyword) ||
                    x.Phone.Contains(keyword));
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                query = query.Where(x => x.Role == role);
            }

            if (isDeleted.HasValue)
            {
                query = query.Where(x => x.IsDeleted == isDeleted.Value);
            }

            var users = query
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.Role = role;
            ViewBag.IsDeleted = isDeleted;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(users);
        }

        public IActionResult Detail(int id, string? returnUrl = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            var userOrders = _context.Orders
                .Where(x => x.UserId == id)
                .OrderByDescending(x => x.OrderDate)
                .ToList();

            var userReviews = _context.Reviews
                .Include(x => x.Product)
                .Where(x => x.UserId == id)
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            ViewBag.ReturnUrl = returnUrl;
            ViewBag.TotalOrders = userOrders.Count;
            ViewBag.TotalReviews = userReviews.Count;
            ViewBag.UserOrders = userOrders;
            ViewBag.UserReviews = userReviews;

            return View(user);
        }

        [HttpGet]
        public IActionResult Edit(int id, string? returnUrl = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            var model = new EditUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address,
                AddressDetail = user.AddressDetail,
                ProvinceCode = user.ProvinceCode,
                DistrictCode = user.DistrictCode,
                WardCode = user.WardCode,
                Role = user.Role,
                IsDeleted = user.IsDeleted
            };

            ViewBag.ReturnUrl = returnUrl;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditUserViewModel model, string? returnUrl)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            model.FullName = model.FullName?.Trim() ?? "";
            model.Email = model.Email?.Trim().ToLower() ?? "";
            model.Phone = model.Phone?.Trim() ?? "";
            model.Address = model.Address?.Trim() ?? "";
            model.AddressDetail = model.AddressDetail?.Trim();

            var validRoles = new[] { "User", "Staff", "Admin" };

            if (!validRoles.Contains(model.Role))
            {
                ModelState.AddModelError("Role", "Vai trò không hợp lệ.");
            }

            if (_context.Users.Any(x => x.Id != model.Id && x.Email.ToLower() == model.Email))
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng.");
            }

            if (_context.Users.Any(x => x.Id != model.Id && x.Phone == model.Phone))
            {
                ModelState.AddModelError("Phone", "Số điện thoại đã tồn tại.");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == model.Id);

            if (user == null)
            {
                return NotFound();
            }

            if (user.Role == "Admin" && model.IsDeleted)
            {
                ModelState.AddModelError("IsDeleted", "Không thể khóa tài khoản Admin.");
            }

            if (!ModelState.IsValid)
            {
                model.Username = user.Username;
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            var oldFullName = user.FullName;
            var oldEmail = user.Email;
            var oldPhone = user.Phone;
            var oldRole = user.Role;
            var oldIsDeleted = user.IsDeleted;

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.Phone = model.Phone;
            user.Address = model.Address;
            user.AddressDetail = model.AddressDetail;
            user.ProvinceCode = model.ProvinceCode;
            user.DistrictCode = model.DistrictCode;
            user.WardCode = model.WardCode;
            user.Role = model.Role;
            user.IsDeleted = model.IsDeleted;
            user.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Update",
                "Quản lý người dùng",
                "User",
                user.Id,
                $"Cập nhật tài khoản: {user.Username}",
                $"Họ tên: {oldFullName}; Email: {oldEmail}; SĐT: {oldPhone}; Vai trò: {oldRole}; Khóa: {oldIsDeleted}",
                $"Họ tên: {user.FullName}; Email: {user.Email}; SĐT: {user.Phone}; Vai trò: {user.Role}; Khóa: {user.IsDeleted}"
            );

            TempData["Success"] = "Cập nhật tài khoản thành công.";
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Lock(int id, string? returnUrl = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == id);

            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản.";
                return RedirectBack(returnUrl);
            }

            if (user.Role == "Admin")
            {
                TempData["Error"] = "Không thể khóa tài khoản Admin.";
                return RedirectBack(returnUrl);
            }

            if (user.Role == "Staff")
            {
                TempData["Error"] = "Không thể khóa tài khoản Staff.";
                return RedirectBack(returnUrl);
            }

            if (user.IsDeleted)
            {
                TempData["Error"] = "Tài khoản này đã bị khóa trước đó.";
                return RedirectBack(returnUrl);
            }

            user.IsDeleted = true;
            user.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Lock",
                "Quản lý người dùng",
                "User",
                user.Id,
                $"Khóa tài khoản: {user.Username}",
                "Trạng thái cũ: Hoạt động",
                "Trạng thái mới: Đã khóa"
            );

            TempData["Success"] = "Đã khóa tài khoản.";
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unlock(int id, string? returnUrl = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == id);

            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản.";
                return RedirectBack(returnUrl);
            }

            if (!user.IsDeleted)
            {
                TempData["Error"] = "Tài khoản này đang hoạt động.";
                return RedirectBack(returnUrl);
            }

            user.IsDeleted = false;
            user.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Unlock",
                "Quản lý người dùng",
                "User",
                user.Id,
                $"Mở khóa tài khoản: {user.Username}",
                "Trạng thái cũ: Đã khóa",
                "Trạng thái mới: Hoạt động"
            );

            TempData["Success"] = "Đã mở khóa tài khoản.";
            return RedirectBack(returnUrl);
        }

        [HttpGet]
        public IActionResult CreateStaff(string? returnUrl = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(new CreateStaffViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStaff(CreateStaffViewModel model, string? returnUrl)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            model.Username = model.Username?.Trim() ?? "";
            model.Email = model.Email?.Trim().ToLower() ?? "";
            model.FullName = model.FullName?.Trim() ?? "";
            model.Phone = model.Phone?.Trim() ?? "";
            model.AddressDetail = model.AddressDetail?.Trim() ?? "";
            model.Address = model.Address?.Trim() ?? "";
            model.Role = model.Role?.Trim() ?? "User";

            var validRoles = new[] { "User", "Staff", "Admin" };

            if (!validRoles.Contains(model.Role))
            {
                ModelState.AddModelError("Role", "Vai trò không hợp lệ.");
            }

            if (_context.Users.Any(x => x.Username.ToLower() == model.Username.ToLower()))
            {
                ModelState.AddModelError("Username", "Tên đăng nhập đã tồn tại.");
            }

            if (_context.Users.Any(x => x.Email.ToLower() == model.Email))
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng.");
            }

            if (_context.Users.Any(x => x.Phone == model.Phone))
            {
                ModelState.AddModelError("Phone", "Số điện thoại đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            var user = new User
            {
                Username = model.Username,
                PasswordHash = model.Password,
                Email = model.Email,
                FullName = model.FullName,
                Phone = model.Phone,
                ProvinceCode = model.ProvinceCode,
                DistrictCode = model.DistrictCode,
                WardCode = model.WardCode,
                AddressDetail = model.AddressDetail,
                Address = model.Address,
                Role = model.Role,
                IsDeleted = false,
                CreatedDate = DateTime.Now
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Create",
                "Quản lý người dùng",
                "User",
                user.Id,
                $"Tạo tài khoản mới: {user.Username} - Vai trò: {user.Role}"
            );

            TempData["Success"] = "Đã tạo tài khoản thành công.";
            return RedirectBack(returnUrl);
        }
    }
}