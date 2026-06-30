using KitaShop.Data;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.ViewComponents
{
    public class NotificationBadgeViewComponent : ViewComponent
    {
        private readonly KitaShopContext _context;

        public NotificationBadgeViewComponent(KitaShopContext context)
        {
            _context = context;
        }

        public IViewComponentResult Invoke()
        {
            var role = HttpContext.Session.GetString("Role");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (role != "User" || userId == null)
            {
                return View(0);
            }

            var unreadCount = _context.Notifications
                .Count(x => x.UserId == userId.Value && !x.IsRead);

            return View(unreadCount);
        }
    }
}