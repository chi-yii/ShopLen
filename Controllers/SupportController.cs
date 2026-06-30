using KitaShop.Data;
using KitaShop.Models;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class SupportController : Controller
    {
        private readonly KitaShopContext _context;

        public SupportController(KitaShopContext context)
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
                TempData["Error"] = "Vui lòng đăng nhập để xem hỗ trợ của bạn.";
                return RedirectToAction("Login", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            var tickets = _context.SupportTickets
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.UpdatedDate ?? x.CreatedDate)
                .ToList();

            return View(tickets);
        }

        [HttpGet]
        public IActionResult Create()
        {
            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để gửi yêu cầu hỗ trợ.";
                return RedirectToAction("Login", "Account");
            }

            var vm = new SupportTicketCreateViewModel();
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId != null)
            {
                var user = _context.Users.FirstOrDefault(x => x.Id == userId.Value && !x.IsDeleted);
                if (user != null)
                {
                    vm.FullName = user.FullName ?? "";
                    vm.Email = user.Email ?? "";
                    vm.Phone = user.Phone ?? "";
                }
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(SupportTicketCreateViewModel model)
        {
            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để gửi yêu cầu hỗ trợ.";
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            var ticket = new SupportTicket
            {
                Code = "HT" + DateTime.Now.ToString("yyMMddHHmmss"),
                UserId = userId,
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                Phone = model.Phone.Trim(),
                Subject = model.Subject.Trim(),
                Priority = string.IsNullOrWhiteSpace(model.Priority) ? "Normal" : model.Priority,
                Status = "Open",
                CreatedDate = DateTime.Now,
                UpdatedDate = DateTime.Now,
                LastReplyDate = DateTime.Now
            };

            _context.SupportTickets.Add(ticket);
            _context.SaveChanges();

            _context.SupportMessages.Add(new SupportMessage
            {
                TicketId = ticket.Id,
                SenderType = "User",
                Message = model.Message.Trim(),
                CreatedDate = DateTime.Now
            });

            _context.SaveChanges();

            TempData["Success"] = "Đã gửi yêu cầu hỗ trợ thành công.";
            return RedirectToAction(nameof(Detail), new { id = ticket.Id });
        }

        [HttpGet]
        public IActionResult Detail(int id)
        {
            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem hỗ trợ của bạn.";
                return RedirectToAction("Login", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            var ticket = _context.SupportTickets
                .FirstOrDefault(x => x.Id == id && x.UserId == userId);

            if (ticket == null)
            {
                return NotFound();
            }

            var vm = new SupportTicketDetailViewModel
            {
                Ticket = ticket,
                Messages = _context.SupportMessages
                    .Where(x => x.TicketId == id)
                    .OrderBy(x => x.CreatedDate)
                    .ToList(),
                ReplyForm = new SupportReplyViewModel
                {
                    TicketId = id
                }
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reply(SupportReplyViewModel model)
        {
            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để phản hồi.";
                return RedirectToAction("Login", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            var ticket = _context.SupportTickets
                .FirstOrDefault(x => x.Id == model.TicketId && x.UserId == userId);

            if (ticket == null)
            {
                return NotFound();
            }

            if (ticket.Status == "Closed")
            {
                TempData["Error"] = "Yêu cầu hỗ trợ này đã đóng.";
                return RedirectToAction(nameof(Detail), new { id = model.TicketId });
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Vui lòng nhập nội dung phản hồi.";
                return RedirectToAction(nameof(Detail), new { id = model.TicketId });
            }

            _context.SupportMessages.Add(new SupportMessage
            {
                TicketId = model.TicketId,
                SenderType = "User",
                Message = model.Message.Trim(),
                CreatedDate = DateTime.Now
            });

            ticket.Status = "Pending";
            ticket.UpdatedDate = DateTime.Now;
            ticket.LastReplyDate = DateTime.Now;

            _context.SaveChanges();

            TempData["Success"] = "Đã gửi phản hồi thành công.";
            return RedirectToAction(nameof(Detail), new { id = model.TicketId });
        }
    }
}