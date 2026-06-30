using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class AdminNewsController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IActivityLogService _activityLogService;

        public AdminNewsController(
            KitaShopContext context,
            IWebHostEnvironment environment,
            IActivityLogService activityLogService)
        {
            _context = context;
            _environment = environment;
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

        public IActionResult Index(string? keyword, string? category)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.News.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Title.Contains(keyword) ||
                    x.Slug.Contains(keyword) ||
                    x.Description.Contains(keyword));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(x => x.Category == category);
            }

            var news = query
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.Category = category;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(news);
        }

        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(new News());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(News model, IFormFile? uploadImage, string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (_context.News.Any(x => x.Slug == model.Slug))
            {
                ModelState.AddModelError("Slug", "Slug đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            var uploadFolder = Path.Combine(_environment.WebRootPath, "images", "news");

            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            if (uploadImage != null && uploadImage.Length > 0)
            {
                var fileName = Guid.NewGuid() + Path.GetExtension(uploadImage.FileName);
                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    uploadImage.CopyTo(stream);
                }

                model.Image = fileName;
            }
            else if (string.IsNullOrWhiteSpace(model.Image))
            {
                model.Image = "default-news.jpg";
            }

            model.CreatedDate = DateTime.Now;

            _context.News.Add(model);
            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Create",
                "Quản lý tin tức",
                "News",
                model.Id,
                $"Thêm tin tức: {model.Title}"
            );

            TempData["Success"] = "Thêm tin tức thành công.";
            return RedirectBack(returnUrl);
        }

        [HttpGet]
        public IActionResult Edit(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var news = _context.News.FirstOrDefault(x => x.Id == id);

            if (news == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(news);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(News model, IFormFile? uploadImage, string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var news = _context.News.FirstOrDefault(x => x.Id == model.Id);

            if (news == null)
            {
                return NotFound();
            }

            if (_context.News.Any(x => x.Slug == model.Slug && x.Id != model.Id))
            {
                ModelState.AddModelError("Slug", "Slug đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            news.Title = model.Title;
            news.Slug = model.Slug;
            news.Category = model.Category;
            news.Description = model.Description;
            news.Content = model.Content;
            news.UpdatedDate = DateTime.Now;

            var uploadFolder = Path.Combine(_environment.WebRootPath, "images", "news");

            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            if (uploadImage != null && uploadImage.Length > 0)
            {
                var fileName = Guid.NewGuid() + Path.GetExtension(uploadImage.FileName);
                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    uploadImage.CopyTo(stream);
                }

                news.Image = fileName;
            }

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Update",
                "Quản lý tin tức",
                "News",
                news.Id,
                $"Cập nhật tin tức: {news.Title}"
            );

            TempData["Success"] = "Cập nhật tin tức thành công.";
            return RedirectBack(returnUrl);
        }

        public IActionResult Detail(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var news = _context.News.FirstOrDefault(x => x.Id == id);

            if (news == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(news);
        }

        [HttpPost]
        public async Task<IActionResult> UploadEditorImage(IFormFile upload)
        {
            if (!IsAdminOrStaff())
            {
                return Unauthorized(new
                {
                    error = new { message = "Bạn không có quyền tải ảnh lên." }
                });
            }

            if (upload == null || upload.Length == 0)
            {
                return BadRequest(new
                {
                    error = new { message = "Không có ảnh được tải lên." }
                });
            }

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(upload.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest(new
                {
                    error = new { message = "Chỉ chấp nhận JPG, JPEG, PNG hoặc WEBP." }
                });
            }

            if (upload.Length > 5 * 1024 * 1024)
            {
                return BadRequest(new
                {
                    error = new { message = "Ảnh không được vượt quá 5MB." }
                });
            }

            var uploadFolder = Path.Combine(_environment.WebRootPath, "images", "news");

            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            var fileName = $"editor_{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(uploadFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                upload.CopyTo(stream);
            }

            var imageUrl = Url.Content("~/images/news/" + fileName);

            await _activityLogService.LogAsync(
                "UploadImage",
                "Quản lý tin tức",
                "NewsEditorImage",
                null,
                $"Tải ảnh vào trình soạn thảo tin tức: {fileName}"
            );

            return Json(new
            {
                uploaded = true,
                fileName,
                url = imageUrl
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var news = _context.News.FirstOrDefault(x => x.Id == id);

            if (news == null)
            {
                return NotFound();
            }

            var newsTitle = news.Title;

            _context.News.Remove(news);
            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Delete",
                "Quản lý tin tức",
                "News",
                id,
                $"Xóa tin tức: {newsTitle}"
            );

            TempData["Success"] = "Xóa tin tức thành công.";
            return RedirectBack(returnUrl);
        }
    }
}