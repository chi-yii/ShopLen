using Microsoft.AspNetCore.Mvc;
using KitaShop.Data;
using KitaShop.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class HomeController : Controller
    {
        private readonly KitaShopContext _context;

        public HomeController(KitaShopContext context)
        {
            _context = context;
        }

        // =========================================================
        // TRANG CHỦ
        // =========================================================
        public IActionResult Index()
{
    var vm = new HomeViewModel();

    try
    {
        vm.Categories = _context.Categories
            .OrderBy(c => c.Name)
            .Take(6)
            .ToList();
    }
    catch (Exception ex)
    {
        return Content("Categories lỗi: " + ex.Message);
    }

    try
    {
        vm.FeaturedProducts = _context.Products
            .Where(p => p.Status == "Active" && p.IsFeatured)
            .OrderByDescending(p => p.CreatedDate)
            .Take(8)
            .ToList();
    }
    catch (Exception ex)
    {
        return Content("FeaturedProducts lỗi: " + ex.Message);
    }

    try
    {
        vm.SaleProducts = _context.Products
            .Where(p => p.Status == "Active" && p.IsSale)
            .OrderByDescending(p => p.CreatedDate)
            .Take(8)
            .ToList();
    }
    catch (Exception ex)
    {
        return Content("SaleProducts lỗi: " + ex.Message);
    }

    try
    {
        vm.NewProducts = _context.Products
            .Where(p => p.Status == "Active" && p.IsNew)
            .OrderByDescending(p => p.CreatedDate)
            .Take(8)
            .ToList();
    }
    catch (Exception ex)
    {
        return Content("NewProducts lỗi: " + ex.Message);
    }

    try
    {
        vm.NewsList = _context.News
            .OrderByDescending(n => n.CreatedDate)
            .Take(3)
            .ToList();
    }
    catch (Exception ex)
    {
        return Content("NewsList lỗi: " + ex.Message);
    }

    try
    {
        vm.Settings = _context.Settings
            .OrderByDescending(s => s.Id)
            .FirstOrDefault();
    }
    catch (Exception ex)
    {
        return Content("Settings lỗi: " + ex.Message);
    }

    return View(vm);
}

        // =========================================================
        // ABOUT / GIỚI THIỆU
        // nếu chưa dùng thì có thể bỏ
        // =========================================================
        public IActionResult About()
        {
            var settings = _context.Settings
                .OrderByDescending(x => x.Id)
                .FirstOrDefault();

            return View(settings);
        }

        // =========================================================
        // TÌM KIẾM NHANH TỪ TRANG CHỦ
        // redirect sang Product/Index
        // =========================================================
        [HttpGet]
        public IActionResult Search(string? keyword)
        {
            return RedirectToAction("Index", "Product", new { keyword });
        }
    }
}