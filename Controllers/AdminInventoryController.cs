using KitaShop.Data;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class AdminInventoryController : Controller
    {
        private readonly KitaShopContext _context;

        public AdminInventoryController(KitaShopContext context)
        {
            _context = context;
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
        public IActionResult Index(string? keyword, string? stockStatus, int lowStock = 5)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (lowStock < 1)
            {
                lowStock = 5;
            }

            var query = _context.ProductVariants
                .Include(x => x.Product)
                    .ThenInclude(x => x.Category)
                .Where(x => x.IsActive && x.Product != null)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Product!.Name.Contains(keyword) ||
                    x.Product.Slug.Contains(keyword) ||
                    x.ColorName.Contains(keyword) ||
                    x.WeightName.Contains(keyword) ||
                    x.DimensionName.Contains(keyword) ||
                    (x.Product.Category != null && x.Product.Category.Name.Contains(keyword)));
            }

            if (!string.IsNullOrWhiteSpace(stockStatus))
            {
                switch (stockStatus)
                {
                    case "available":
                        query = query.Where(x => x.Stock > lowStock);
                        break;

                    case "low":
                        query = query.Where(x => x.Stock > 0 && x.Stock <= lowStock);
                        break;

                    case "out":
                        query = query.Where(x => x.Stock == 0);
                        break;
                }
            }

            var variants = query
                .OrderBy(x => x.Stock)
                .ThenBy(x => x.Product!.Name)
                .ThenBy(x => x.ColorName)
                .ThenBy(x => x.WeightName)
                .ThenBy(x => x.DimensionName)
                .ToList();

            var productIds = variants
                .Select(x => x.ProductId)
                .Distinct()
                .ToList();

            var colorImages = _context.ProductColors
                .Where(x => productIds.Contains(x.ProductId))
                .Select(x => new
                {
                    x.ProductId,
                    x.ColorName,
                    x.PreviewImage
                })
                .ToList();

            var items = variants
                .Select(x =>
                {
                    var colorImage = colorImages.FirstOrDefault(c =>
                        c.ProductId == x.ProductId &&
                        c.ColorName.Trim().ToLower() == (x.ColorName ?? "").Trim().ToLower());

                    return new AdminInventoryVariantViewModel
                    {
                        VariantId = x.Id,
                        ProductId = x.ProductId,
                        ProductName = x.Product!.Name,
                        Slug = x.Product.Slug,
                        Image = x.Product.Image,
                        ImageFolder = x.Product.ImageFolder,
                        ColorPreviewImage = colorImage?.PreviewImage,

                        CategoryName = x.Product.Category != null
                            ? x.Product.Category.Name
                            : "Chưa có danh mục",

                        ColorName = x.ColorName,
                        WeightName = x.WeightName,
                        DimensionName = x.DimensionName,

                        Stock = x.Stock,

                        StockStatus = x.Stock == 0
                            ? "out"
                            : x.Stock <= lowStock
                                ? "low"
                                : "available"
                    };
                })
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.StockStatus = stockStatus;
            ViewBag.LowStock = lowStock;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            ViewBag.TotalVariants = _context.ProductVariants.Count(x => x.IsActive);
            ViewBag.OutOfStockVariants = _context.ProductVariants.Count(x => x.IsActive && x.Stock == 0);
            ViewBag.LowStockVariants = _context.ProductVariants.Count(x => x.IsActive && x.Stock > 0 && x.Stock <= lowStock);
            ViewBag.AvailableVariants = _context.ProductVariants.Count(x => x.IsActive && x.Stock > lowStock);

            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStock(int id, int stock, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var variant = _context.ProductVariants
                .FirstOrDefault(x => x.Id == id);

            if (variant == null)
            {
                return NotFound();
            }

            if (stock < 0)
            {
                TempData["Error"] = "Số lượng tồn kho không được âm.";
                return RedirectBack(returnUrl);
            }

            variant.Stock = stock;
            variant.UpdatedDate = DateTime.Now;

            SyncProductStock(variant.ProductId);
            SyncProductColorStock(variant.ProductId, variant.ColorName);

            _context.SaveChanges();

            TempData["Success"] = "Cập nhật tồn kho biến thể thành công.";
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleVariantStatus(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var variant = _context.ProductVariants
                .FirstOrDefault(x => x.Id == id);

            if (variant == null)
            {
                return NotFound();
            }

            variant.IsActive = !variant.IsActive;
            variant.UpdatedDate = DateTime.Now;

            SyncProductStock(variant.ProductId);
            SyncProductColorStock(variant.ProductId, variant.ColorName);

            _context.SaveChanges();

            TempData["Success"] = variant.IsActive
                ? "Đã bật biến thể tồn kho."
                : "Đã tạm ngưng biến thể tồn kho.";

            return RedirectBack(returnUrl);
        }

        private void SyncProductStock(int productId)
        {
            var product = _context.Products
                .FirstOrDefault(x => x.Id == productId);

            if (product == null)
            {
                return;
            }

            product.Stock = _context.ProductVariants
                .Where(x => x.ProductId == productId && x.IsActive)
                .Sum(x => x.Stock);

            product.UpdatedDate = DateTime.Now;
        }

        private void SyncProductColorStock(int productId, string? colorName)
        {
            if (string.IsNullOrWhiteSpace(colorName))
            {
                return;
            }

            colorName = colorName.Trim();

            var color = _context.ProductColors
                .FirstOrDefault(x =>
                    x.ProductId == productId &&
                    x.ColorName == colorName);

            if (color == null)
            {
                return;
            }

            color.ColorStock = _context.ProductVariants
                .Where(x =>
                    x.ProductId == productId &&
                    x.ColorName == colorName &&
                    x.IsActive)
                .Sum(x => x.Stock);
        }
    }
}