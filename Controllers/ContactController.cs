using KitaShop.Data;
using KitaShop.Models;
using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class ContactController : Controller
    {
        private readonly KitaShopContext _context;

        public ContactController(KitaShopContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(new Contact());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(Contact model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Reply = null;
            model.IsReplied = false;
            model.CreatedDate = DateTime.Now;

            _context.Contacts.Add(model);
            _context.SaveChanges();

            TempData["Success"] = "Gửi liên hệ thành công. Shop sẽ phản hồi sớm nhất.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult MyContact(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return View(new List<Contact>());
            }

            var contacts = _context.Contacts
                .Where(x => x.Email == email)
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            ViewBag.Email = email;
            return View(contacts);
        }
    }
}