using Microsoft.AspNetCore.Mvc;

namespace KitaShop.Controllers
{
    public class PolicyController : Controller
    {
        [Route("chinh-sach-bao-mat")]
        public IActionResult Privacy()
        {
            ViewData["Title"] = "Chính sách bảo mật thông tin";
            return View();
        }

        [Route("dieu-khoan-dich-vu")]
        public IActionResult Terms()
        {
            ViewData["Title"] = "Điều khoản dịch vụ";
            return View();
        }

        [Route("chinh-sach-doi-tra")]
        public IActionResult ReturnPolicy()
        {
            ViewData["Title"] = "Chính sách đổi trả / hoàn tiền";
            return View();
        }

        [Route("chinh-sach-van-chuyen")]
        public IActionResult Shipping()
        {
            ViewData["Title"] = "Chính sách vận chuyển";
            return View();
        }

        [Route("huong-dan-mua-hang")]
        public IActionResult BuyingGuide()
        {
            ViewData["Title"] = "Hướng dẫn mua hàng";
            return View();
        }
    }
}