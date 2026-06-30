using KitaShop.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class AdminActivityLogController : Controller
    {
        private readonly KitaShopContext _context;

        public AdminActivityLogController(KitaShopContext context)
        {
            _context = context;
        }

        private bool IsAdminOrStaff()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin" || role == "Staff";
        }

        public async Task<IActionResult> Index(
            string? keyword,
            string? moduleName,
            string? actionType)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.ActivityLogs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    (x.Username != null && x.Username.Contains(keyword)) ||
                    (x.Description != null && x.Description.Contains(keyword)));
            }

            if (!string.IsNullOrWhiteSpace(moduleName))
            {
                query = query.Where(x => x.ModuleName == moduleName);
            }

            if (!string.IsNullOrWhiteSpace(actionType))
            {
                query = query.Where(x => x.ActionType == actionType);
            }

            var logs = await query
                .OrderByDescending(x => x.CreatedDate)
                .Take(300)
                .ToListAsync();

            ViewBag.Keyword = keyword;
            ViewBag.ModuleName = moduleName;
            ViewBag.ActionType = actionType;

            return View(logs);
        }
    }
}