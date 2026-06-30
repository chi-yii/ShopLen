using KitaShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class WishlistController : Controller
    {
        private readonly KitaShopContext _context;

        public WishlistController(KitaShopContext context)
        {
            _context = context;
        }

        private List<int> GetWishlistIds()
        {
            var wishlist = HttpContext.Session.GetString("Wishlist");
            return string.IsNullOrWhiteSpace(wishlist)
                ? new List<int>()
                : wishlist.Split(',').Select(int.Parse).ToList();
        }

        private void SaveWishlistIds(List<int> ids)
        {
            HttpContext.Session.SetString("Wishlist", string.Join(",", ids));
            HttpContext.Session.SetInt32("WishlistCount", ids.Count);
        }

        public IActionResult Index()
        {
            var ids = GetWishlistIds();

            var products = _context.Products
                .Where(p => ids.Contains(p.Id))
                .ToList();

            return View(products);
        }

       public IActionResult Add(int id)
{
    var ids = GetWishlistIds();

    if (!ids.Contains(id))
    {
        ids.Add(id);
        SaveWishlistIds(ids);
        TempData["Success"] = "Đã thêm sản phẩm vào danh sách yêu thích.";
    }
    else
    {
        TempData["Error"] = "Sản phẩm đã có trong danh sách yêu thích.";
    }

    return Redirect(Request.Headers["Referer"].ToString());
}

        public IActionResult Remove(int id)
        {
            var ids = GetWishlistIds();

            if (ids.Contains(id))
            {
                ids.Remove(id);
                SaveWishlistIds(ids);
            }

            TempData["Success"] = "Đã xoá sản phẩm khỏi danh sách yêu thích.";
            return RedirectToAction("Index");
        }
        [HttpPost]
public IActionResult Toggle(int id)
{
    var ids = GetWishlistIds();
    bool isAdded;

    if (ids.Contains(id))
    {
        ids.Remove(id);
        isAdded = false;
    }
    else
    {
        ids.Add(id);
        isAdded = true;
    }

    SaveWishlistIds(ids);

    return Json(new
    {
        success = true,
        isAdded = isAdded,
        count = ids.Count
    });
}
    }
}