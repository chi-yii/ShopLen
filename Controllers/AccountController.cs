using KitaShop.Data;
using KitaShop.Models;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class AccountController : Controller
    {
        private readonly KitaShopContext _context;

        public AccountController(KitaShopContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (!string.IsNullOrEmpty(HttpContext.Session.GetString("Username")))
            {
                return RedirectToAction("Index", "Home");
            }

            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = _context.Users.FirstOrDefault(x =>
                x.Username == model.Username &&
                x.PasswordHash == model.Password);

            if (user == null)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                return View(model);
            }

            if (user.IsDeleted)
            {
                ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa.");
                return View(model);
            }
            HttpContext.Session.Remove("Cart");
            HttpContext.Session.SetInt32("CartCount", 0);

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("Role", user.Role);
            HttpContext.Session.SetString("FullName", user.FullName);
            var userCart = _context.Carts.FirstOrDefault(x => x.UserId == user.Id);

var cartCount = 0;

if (userCart != null)
{
    cartCount = _context.CartItems.Count(x => x.CartId == userCart.Id);
}

HttpContext.Session.SetInt32("CartCount", cartCount);

            if (user.Role == "Admin" || user.Role == "Staff")
            {
                return RedirectToAction("Index", "Admin");
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
public IActionResult Register()
{
    if (!string.IsNullOrEmpty(HttpContext.Session.GetString("Username")))
    {
        return RedirectToAction("Index", "Home");
    }

    return View(new RegisterViewModel());
}

[HttpPost]
[ValidateAntiForgeryToken]
public IActionResult Register(RegisterViewModel model)
{
    model.Username = model.Username?.Trim() ?? "";
    model.Email = model.Email?.Trim().ToLower() ?? "";
    model.FullName = model.FullName?.Trim() ?? "";
    model.Phone = model.Phone?.Trim() ?? "";
    model.AddressDetail = model.AddressDetail?.Trim() ?? "";
    model.Address = model.Address?.Trim() ?? "";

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

        Role = "User",
        IsDeleted = false,
        CreatedDate = DateTime.Now
    };

    _context.Users.Add(user);
    _context.SaveChanges();

    TempData["Success"] = "Đăng ký tài khoản thành công. Vui lòng đăng nhập.";
    return RedirectToAction(nameof(Login));
}
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = _context.Users.FirstOrDefault(x =>
                x.Username == model.Username &&
                x.Email == model.Email);

            if (user == null)
            {
                ModelState.AddModelError("", "Không tìm thấy tài khoản phù hợp với thông tin đã nhập.");
                return View(model);
            }

            if (user.IsDeleted)
            {
                ModelState.AddModelError("", "Tài khoản này đang bị khóa.");
                return View(model);
            }

            user.PasswordHash = model.NewPassword;
            user.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            TempData["Success"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";
            return RedirectToAction(nameof(Login));
        }

        public IActionResult Logout()
{
    HttpContext.Session.Remove("UserId");
    HttpContext.Session.Remove("Username");
    HttpContext.Session.Remove("Role");
    HttpContext.Session.Remove("FullName");

    HttpContext.Session.Remove("Cart");
    HttpContext.Session.SetInt32("CartCount", 0);

    TempData["Success"] = "Đăng xuất thành công.";
    return RedirectToAction("Index", "Home");
}

        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Profile()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem hồ sơ.";
                return RedirectToAction("Login");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == userId.Value);
            if (user == null)
            {
                HttpContext.Session.Clear();
                TempData["Error"] = "Không tìm thấy tài khoản.";
                return RedirectToAction("Login");
            }

            var vm = new ProfileUpdateViewModel
            {
                Id = user.Id,
                Username = user.Username,
                FullName = user.FullName ?? "",
                Email = user.Email ?? "",
                Phone = user.Phone ?? "",
                Address = user.Address ?? "",
                ProvinceCode = user.ProvinceCode,
                DistrictCode = user.DistrictCode,
                WardCode = user.WardCode,
                AddressDetail = user.AddressDetail,
                Role = user.Role ?? "",
                CreatedDate = user.CreatedDate,
                Avatar = user.Avatar
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Profile(ProfileUpdateViewModel model, IFormFile? uploadAvatar)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để tiếp tục.";
                return RedirectToAction("Login");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == userId.Value);
            if (user == null)
            {
                HttpContext.Session.Clear();
                TempData["Error"] = "Không tìm thấy tài khoản.";
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                model.Username = user.Username;
                model.Role = user.Role ?? "";
                model.CreatedDate = user.CreatedDate;
                model.Avatar = user.Avatar;
                return View(model);
            }

            bool emailExists = _context.Users.Any(x => x.Email == model.Email && x.Id != user.Id);
            if (emailExists)
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng.");
                model.Username = user.Username;
                model.Role = user.Role ?? "";
                model.CreatedDate = user.CreatedDate;
                model.Avatar = user.Avatar;
                return View(model);
            }

            if (uploadAvatar != null && uploadAvatar.Length > 0)
            {
                if (uploadAvatar.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("", "Ảnh đại diện không được vượt quá 2MB.");
                    model.Username = user.Username;
                    model.Role = user.Role ?? "";
                    model.CreatedDate = user.CreatedDate;
                    model.Avatar = user.Avatar;
                    return View(model);
                }

                var extension = Path.GetExtension(uploadAvatar.FileName).ToLower();
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError("", "Ảnh đại diện chỉ chấp nhận JPG, JPEG, PNG hoặc WEBP.");
                    model.Username = user.Username;
                    model.Role = user.Role ?? "";
                    model.CreatedDate = user.CreatedDate;
                    model.Avatar = user.Avatar;
                    return View(model);
                }

                var folderPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "avatars");
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                var fileName = $"avatar_{user.Id}_{DateTime.Now:yyyyMMddHHmmss}{extension}";
                var filePath = Path.Combine(folderPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    uploadAvatar.CopyTo(stream);
                }

                user.Avatar = fileName;
            }

            user.FullName = model.FullName.Trim();
            user.Email = model.Email.Trim();
            user.Phone = model.Phone.Trim();

            user.ProvinceCode = model.ProvinceCode;
            user.DistrictCode = model.DistrictCode;
            user.WardCode = model.WardCode;
            user.AddressDetail = model.AddressDetail?.Trim();

            user.Address = model.Address?.Trim() ?? "";
            user.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            HttpContext.Session.SetString("FullName", user.FullName ?? "");
            TempData["Success"] = "Cập nhật hồ sơ thành công.";
            return RedirectToAction("Profile");
        }

        public IActionResult ChangePassword()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để tiếp tục.";
                return RedirectToAction("Login");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(ChangePasswordViewModel model)
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để tiếp tục.";
                return RedirectToAction("Login");
            }

            var user = _context.Users.FirstOrDefault(x => x.Id == userId.Value);
            if (user == null)
            {
                HttpContext.Session.Clear();
                TempData["Error"] = "Không tìm thấy tài khoản.";
                return RedirectToAction("Login");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (user.PasswordHash != model.CurrentPassword)
            {
                ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng.");
                return View(model);
            }

            if (model.CurrentPassword == model.NewPassword)
            {
                ModelState.AddModelError("NewPassword", "Mật khẩu mới không được trùng mật khẩu hiện tại.");
                return View(model);
            }

            user.PasswordHash = model.NewPassword;
            user.UpdatedDate = DateTime.Now;
            _context.SaveChanges();

            TempData["Success"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Profile");
        }
    }
}