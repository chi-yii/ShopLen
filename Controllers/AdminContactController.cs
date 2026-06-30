using KitaShop.Data;
using KitaShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class AdminContactController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IActivityLogService _activityLogService;

        public AdminContactController(
            KitaShopContext context,
            IActivityLogService activityLogService)
        {
            _context = context;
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

        private IActionResult RedirectToDetail(int id, string? returnUrl)
        {
            return RedirectToAction(nameof(Detail), new
            {
                id,
                returnUrl
            });
        }

        public IActionResult Index(string? keyword, bool? isReplied)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.Contacts.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    (x.Name != null && x.Name.Contains(keyword)) ||
                    (x.Email != null && x.Email.Contains(keyword)) ||
                    (x.Message != null && x.Message.Contains(keyword)) ||
                    (x.Reply != null && x.Reply.Contains(keyword))
                );
            }

            if (isReplied.HasValue)
            {
                query = query.Where(x => x.IsReplied == isReplied.Value);
            }

            var contacts = query
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.IsReplied = isReplied;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(contacts);
        }

        [HttpGet]
        public IActionResult Detail(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var contact = _context.Contacts.FirstOrDefault(x => x.Id == id);

            if (contact == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;

            return View(contact);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(int id, string reply, string? returnUrl)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var contact = _context.Contacts.FirstOrDefault(x => x.Id == id);

            if (contact == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(reply))
            {
                TempData["Error"] = "Nội dung phản hồi không được để trống.";
                return RedirectToDetail(id, returnUrl);
            }

            contact.Reply = reply.Trim();
            contact.IsReplied = true;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Reply",
                "Quản lý liên hệ",
                "Contact",
                contact.Id,
                $"Phản hồi liên hệ của khách hàng: {contact.Name} - {contact.Email}"
            );

            TempData["Success"] = "Đã lưu phản hồi thành công.";
            return RedirectToDetail(id, returnUrl);
        }
    }
}