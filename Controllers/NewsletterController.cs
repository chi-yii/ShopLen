using KitaShop.Data;
using KitaShop.Models;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class NewsletterController : Controller
    {
        private readonly KitaShopContext _context;

        public NewsletterController(KitaShopContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Subscribe(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["NewsletterError"] = "Vui lòng nhập email.";
                return RedirectToAction("Index", "Home");
            }

            email = email.Trim().ToLower();

            if (!IsValidEmail(email))
            {
                TempData["NewsletterError"] = "Email không hợp lệ.";
                return RedirectToAction("Index", "Home");
            }

            var existing = _context.NewsletterSubscribers
                .FirstOrDefault(x => x.Email.ToLower() == email);

            if (existing != null)
            {
                if (!existing.IsActive)
                {
                    existing.IsActive = true;
                    _context.SaveChanges();
                    TempData["NewsletterSuccess"] = "Email của bạn đã được đăng ký lại.";
                }
                else
                {
                    TempData["NewsletterError"] = "Email này đã đăng ký rồi.";
                }

                return RedirectToAction("Index", "Home");
            }

            _context.NewsletterSubscribers.Add(new NewsletterSubscriber
            {
                Email = email,
                CreatedDate = DateTime.Now,
                IsActive = true
            });

            _context.SaveChanges();

            TempData["Success"] = "Đăng ký nhận tin thành công.";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Unsubscribe(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Vui lòng nhập email để hủy đăng ký.";
                return RedirectToAction("Index", "Home");
            }

            email = email.Trim().ToLower();

            if (!IsValidEmail(email))
            {
               TempData["Error"] = "Email không hợp lệ.";
                return RedirectToAction("Index", "Home");
            }

            var subscriber = _context.NewsletterSubscribers
                .FirstOrDefault(x => x.Email.ToLower() == email);

            if (subscriber == null)
            {
                TempData["NewsletterError"] = "Không tìm thấy email trong danh sách đăng ký.";
                return RedirectToAction("Index", "Home");
            }

            if (!subscriber.IsActive)
            {
                TempData["NewsletterError"] = "Email này đã hủy đăng ký trước đó.";
                return RedirectToAction("Index", "Home");
            }

            subscriber.IsActive = false;
            _context.SaveChanges();

            TempData["NewsletterSuccess"] = "Hủy đăng ký nhận tin thành công.";
            return RedirectToAction("Index", "Home");
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
        [HttpPost]
[ValidateAntiForgeryToken]
public IActionResult SubscribeAjax(string email)
{
    if (string.IsNullOrWhiteSpace(email))
    {
        return Json(new
        {
            success = false,
            message = "Vui lòng nhập email để đăng ký nhận tin."
        });
    }

    email = email.Trim();

    var existed = _context.NewsletterSubscribers
        .FirstOrDefault(x => x.Email == email);

    if (existed != null)
    {
        if (existed.IsActive)
        {
            return Json(new
            {
                success = false,
                message = "Email này đã đăng ký nhận tin trước đó."
            });
        }

        existed.IsActive = true;
        _context.SaveChanges();

        return Json(new
        {
            success = true,
            message = "Đăng ký nhận tin thành công."
        });
    }

    var subscriber = new NewsletterSubscriber
    {
        Email = email,
        CreatedDate = DateTime.Now,
        IsActive = true
    };

    _context.NewsletterSubscribers.Add(subscriber);
    _context.SaveChanges();

    return Json(new
    {
        success = true,
        message = "Đăng ký nhận tin thành công."
    });
}
    }
}