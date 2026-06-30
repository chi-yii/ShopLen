using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace KitaShop.Controllers
{
    public class AdminCategoryController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IActivityLogService _activityLogService;

        public AdminCategoryController(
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

        private string GenerateSlug(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return "danh-muc";
            }

            string text = input.Trim().ToLowerInvariant();

            text = text.Replace("đ", "d").Replace("Đ", "d");

            string normalized = text.Normalize(NormalizationForm.FormD);
            var stringBuilder = new StringBuilder();

            foreach (char c in normalized)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(c);

                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(c);
                }
            }

            string slug = stringBuilder
                .ToString()
                .Normalize(NormalizationForm.FormC);

            slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
            slug = Regex.Replace(slug, @"[\s-]+", "-");
            slug = slug.Trim('-');

            return string.IsNullOrWhiteSpace(slug) ? "danh-muc" : slug;
        }

        private string CreateUniqueSlug(string baseSlug, int? currentId = null)
        {
            string slug = baseSlug;
            int counter = 2;

            while (_context.Categories.Any(x =>
                       x.Slug == slug &&
                       (!currentId.HasValue || x.Id != currentId.Value)))
            {
                slug = $"{baseSlug}-{counter}";
                counter++;
            }

            return slug;
        }

        public IActionResult Index(string? keyword)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.Categories.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Name.Contains(keyword) ||
                    (x.Slug != null && x.Slug.Contains(keyword)) ||
                    (x.Description != null && x.Description.Contains(keyword)));
            }

            var categories = query
                .OrderBy(x => x.Name)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(categories);
        }

        public IActionResult Detail(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var category = _context.Categories.FirstOrDefault(x => x.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;
            ViewBag.ProductCount = _context.Products.Count(x => x.CategoryId == id);
            ViewBag.Products = _context.Products
                .Where(x => x.CategoryId == id)
                .OrderByDescending(x => x.CreatedDate)
                .Take(8)
                .ToList();

            return View(category);
        }

        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(new Category());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Category model, IFormFile? uploadImage, string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            model.Name = model.Name?.Trim() ?? "";
            model.Slug = string.IsNullOrWhiteSpace(model.Slug)
                ? GenerateSlug(model.Name)
                : GenerateSlug(model.Slug);

            model.Slug = CreateUniqueSlug(model.Slug);

            if (_context.Categories.Any(x => x.Name == model.Name))
            {
                ModelState.AddModelError("Name", "Tên danh mục đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            if (uploadImage != null && uploadImage.Length > 0)
            {
                var folderName = "categories";
                var uploadFolder = Path.Combine(_environment.WebRootPath, folderName);

                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                var fileName = Guid.NewGuid() + Path.GetExtension(uploadImage.FileName);
                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    uploadImage.CopyTo(stream);
                }

                model.Image = fileName;
            }

            model.CreatedDate = DateTime.Now;

            _context.Categories.Add(model);
            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Create",
                "Quản lý danh mục",
                "Category",
                model.Id,
                $"Thêm danh mục: {model.Name}"
            );

            TempData["Success"] = "Thêm danh mục thành công.";
            return RedirectBack(returnUrl);
        }

        [HttpGet]
        public IActionResult Edit(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var category = _context.Categories.FirstOrDefault(x => x.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Category model, IFormFile? uploadImage, string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var category = _context.Categories.FirstOrDefault(x => x.Id == model.Id);

            if (category == null)
            {
                return NotFound();
            }

            model.Name = model.Name?.Trim() ?? "";
            model.Slug = string.IsNullOrWhiteSpace(model.Slug)
                ? GenerateSlug(model.Name)
                : GenerateSlug(model.Slug);

            model.Slug = CreateUniqueSlug(model.Slug, model.Id);

            if (_context.Categories.Any(x => x.Name == model.Name && x.Id != model.Id))
            {
                ModelState.AddModelError("Name", "Tên danh mục đã tồn tại.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }

            category.Name = model.Name;
            category.Slug = model.Slug;
            category.Description = model.Description;

            if (uploadImage != null && uploadImage.Length > 0)
            {
                var folderName = "categories";
                var uploadFolder = Path.Combine(_environment.WebRootPath, folderName);

                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                var fileName = Guid.NewGuid() + Path.GetExtension(uploadImage.FileName);
                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    uploadImage.CopyTo(stream);
                }

                category.Image = fileName;
            }

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Update",
                "Quản lý danh mục",
                "Category",
                category.Id,
                $"Cập nhật danh mục: {category.Name}"
            );

            TempData["Success"] = "Cập nhật danh mục thành công.";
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

            var category = _context.Categories.FirstOrDefault(x => x.Id == id);

            if (category == null)
            {
                return NotFound();
            }

            var hasProducts = _context.Products.Any(x => x.CategoryId == id);

            if (hasProducts)
            {
                TempData["Error"] = "Không thể xóa danh mục vì đang có sản phẩm thuộc danh mục này.";
                return RedirectBack(returnUrl);
            }

            var categoryName = category.Name;

            _context.Categories.Remove(category);
            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Delete",
                "Quản lý danh mục",
                "Category",
                id,
                $"Xóa danh mục: {categoryName}"
            );

            TempData["Success"] = "Xóa danh mục thành công.";
            return RedirectBack(returnUrl);
        }
    }
}