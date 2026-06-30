using KitaShop.Data;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class AdminNewsletterController : Controller
    {
        private readonly KitaShopContext _context;

        public AdminNewsletterController(KitaShopContext context)
        {
            _context = context;
        }

        private bool IsAdminOrStaff()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin" || role == "Staff";
        }

        public IActionResult Index()
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var subscribers = _context.NewsletterSubscribers
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            return View(subscribers);
        }
    }
}