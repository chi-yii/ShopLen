using KitaShop.Data;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class NotificationController : Controller
    {
        private readonly KitaShopContext _context;

        public NotificationController(KitaShopContext context)
        {
            _context = context;
        }

        private bool IsLoggedInUser()
        {
            return HttpContext.Session.GetString("Role") == "User";
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem thông báo.";
                return RedirectToAction("Login", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var notifications = _context.Notifications
                .Where(x => x.UserId == userId.Value)
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            return View(notifications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkAsRead(int id)
        {
            if (!IsLoggedInUser())
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserId");
            var notification = _context.Notifications
                .FirstOrDefault(x => x.Id == id && x.UserId == userId);

            if (notification == null)
            {
                return NotFound();
            }

            notification.IsRead = true;
            _context.SaveChanges();

            if (!string.IsNullOrWhiteSpace(notification.Link))
            {
                return Redirect(notification.Link);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult MarkAllAsRead()
        {
            if (!IsLoggedInUser())
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var notifications = _context.Notifications
                .Where(x => x.UserId == userId.Value && !x.IsRead)
                .ToList();

            foreach (var item in notifications)
            {
                item.IsRead = true;
            }

            _context.SaveChanges();

            TempData["Success"] = "Đã đánh dấu tất cả là đã đọc.";
            return RedirectToAction(nameof(Index));
        }
    }
}