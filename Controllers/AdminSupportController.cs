using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class AdminSupportController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IActivityLogService _activityLogService;

        public AdminSupportController(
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

        private IActionResult RedirectBack(string? returnUrl, int? id = null)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            if (id.HasValue)
            {
                return RedirectToAction(nameof(Detail), new { id = id.Value });
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Index(string? status, string? keyword)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            ViewBag.TotalTickets = _context.SupportTickets.Count();

            ViewBag.PendingTickets = _context.SupportTickets.Count(x =>
                x.Status == "Open" || x.Status == "Pending");

            ViewBag.RepliedTickets = _context.SupportTickets.Count(x =>
                x.Status == "Answered" || x.Status == "Closed");

            var query = _context.SupportTickets.AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x => x.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Code.Contains(keyword) ||
                    x.FullName.Contains(keyword) ||
                    x.Email.Contains(keyword) ||
                    x.Phone.Contains(keyword) ||
                    x.Subject.Contains(keyword));
            }

            var tickets = query
                .OrderByDescending(x => x.UpdatedDate ?? x.CreatedDate)
                .ToList();

            var vm = new AdminSupportInboxViewModel
            {
                Tickets = tickets,
                ActiveTicket = null,
                Messages = new List<SupportMessage>(),
                ReplyForm = new SupportReplyViewModel(),
                StatusFilter = status,
                Keyword = keyword
            };

            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(vm);
        }

        [HttpGet]
        public IActionResult Detail(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var ticket = _context.SupportTickets.FirstOrDefault(x => x.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            var messages = _context.SupportMessages
                .Where(x => x.TicketId == id)
                .OrderBy(x => x.CreatedDate)
                .ToList();

            var vm = new SupportTicketDetailViewModel
            {
                Ticket = ticket,
                Messages = messages,
                ReplyForm = new SupportReplyViewModel
                {
                    TicketId = ticket.Id
                }
            };

            ViewBag.ReturnUrl = returnUrl;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(
            SupportReplyViewModel model,
            string status = "Answered",
            string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var ticket = _context.SupportTickets.FirstOrDefault(x => x.Id == model.TicketId);

            if (ticket == null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(model.Message))
            {
                TempData["Error"] = "Vui lòng nhập nội dung phản hồi.";
                return RedirectBack(returnUrl, model.TicketId);
            }

            var oldStatus = ticket.Status;

            _context.SupportMessages.Add(new SupportMessage
            {
                TicketId = model.TicketId,
                SenderType = "Admin",
                Message = model.Message.Trim(),
                CreatedDate = DateTime.Now
            });

            ticket.Status = string.IsNullOrWhiteSpace(status) ? "Answered" : status;
            ticket.UpdatedDate = DateTime.Now;
            ticket.LastReplyDate = DateTime.Now;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Reply",
                "Hỗ trợ khách hàng",
                "SupportTicket",
                ticket.Id,
                $"Phản hồi yêu cầu hỗ trợ {ticket.Code} - {ticket.Subject}",
                $"Trạng thái cũ: {oldStatus}",
                $"Trạng thái mới: {ticket.Status}"
            );

            TempData["Success"] = "Đã phản hồi khách hàng.";
            return RedirectBack(returnUrl, model.TicketId);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var validStatuses = new[] { "Open", "Pending", "Answered", "Closed" };

            if (!validStatuses.Contains(status))
            {
                TempData["Error"] = "Trạng thái không hợp lệ.";
                return RedirectBack(returnUrl, id);
            }

            var ticket = _context.SupportTickets.FirstOrDefault(x => x.Id == id);

            if (ticket == null)
            {
                return NotFound();
            }

            var oldStatus = ticket.Status;

            ticket.Status = status;
            ticket.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "UpdateStatus",
                "Hỗ trợ khách hàng",
                "SupportTicket",
                ticket.Id,
                $"Cập nhật trạng thái yêu cầu hỗ trợ {ticket.Code} - {ticket.Subject}: {oldStatus} → {ticket.Status}",
                $"Trạng thái cũ: {oldStatus}",
                $"Trạng thái mới: {ticket.Status}"
            );

            TempData["Success"] = "Đã cập nhật trạng thái.";
            return RedirectBack(returnUrl, id);
        }
    }
}