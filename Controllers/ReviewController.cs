using KitaShop.Data;
using KitaShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class ReviewController : Controller
    {
        private readonly KitaShopContext _context;

        public ReviewController(KitaShopContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create(int productId, int orderId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = _context.Orders.FirstOrDefault(x =>
                x.Id == orderId &&
                x.UserId == userId &&
                x.OrderStatus == "Completed");

            if (order == null)
            {
                TempData["Error"] = "Bạn chỉ có thể đánh giá sản phẩm trong đơn hàng đã hoàn thành.";
                return RedirectToAction("Index", "Order");
            }

            var orderDetail = _context.OrderDetails
                .Include(x => x.Product)
                .FirstOrDefault(x =>
                    x.OrderId == orderId &&
                    x.ProductId == productId);

            if (orderDetail == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm trong đơn hàng.";
                return RedirectToAction("Detail", "Order", new { id = orderId });
            }

            var existedReview = _context.Reviews.Any(x =>
                x.ProductId == productId &&
                x.UserId == userId.Value);

            if (existedReview)
            {
                TempData["Error"] = "Bạn đã đánh giá sản phẩm này rồi.";
                return RedirectToAction("Detail", "Order", new { id = orderId });
            }

            ViewBag.OrderDetail = orderDetail;
            ViewBag.OrderId = orderId;
            ViewBag.ProductId = productId;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(int productId, int orderId, int rating, string comment)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var order = _context.Orders.FirstOrDefault(x =>
                x.Id == orderId &&
                x.UserId == userId &&
                x.OrderStatus == "Completed");

            if (order == null)
            {
                TempData["Error"] = "Bạn chỉ có thể đánh giá sản phẩm trong đơn hàng đã hoàn thành.";
                return RedirectToAction("Index", "Order");
            }

            var hasProductInOrder = _context.OrderDetails.Any(x =>
                x.OrderId == orderId &&
                x.ProductId == productId);

            if (!hasProductInOrder)
            {
                TempData["Error"] = "Sản phẩm không thuộc đơn hàng này.";
                return RedirectToAction("Detail", "Order", new { id = orderId });
            }

            var existedReview = _context.Reviews.Any(x =>
                x.ProductId == productId &&
                x.UserId == userId.Value);

            if (existedReview)
            {
                TempData["Error"] = "Bạn đã đánh giá sản phẩm này rồi.";
                return RedirectToAction("Detail", "Order", new { id = orderId });
            }

            if (rating < 1 || rating > 5)
            {
                TempData["Error"] = "Vui lòng chọn số sao từ 1 đến 5.";
                return RedirectToAction(nameof(Create), new { productId, orderId });
            }

            if (string.IsNullOrWhiteSpace(comment))
            {
                TempData["Error"] = "Vui lòng nhập nội dung đánh giá.";
                return RedirectToAction(nameof(Create), new { productId, orderId });
            }

            var review = new Review
            {
                ProductId = productId,
                UserId = userId.Value,
                Rating = rating,
                Comment = comment.Trim(),
                CreatedDate = DateTime.Now
            };

            _context.Reviews.Add(review);
            _context.SaveChanges();

            UpdateProductRating(productId);

            TempData["Success"] = "Cảm ơn bạn đã đánh giá sản phẩm.";
            return RedirectToAction("Detail", "Order", new { id = orderId });
        }

        private void UpdateProductRating(int productId)
        {
            var product = _context.Products.FirstOrDefault(x => x.Id == productId);

            if (product == null)
            {
                return;
            }

            var reviews = _context.Reviews
                .Where(x => x.ProductId == productId)
                .ToList();

            product.ReviewCount = reviews.Count;
            product.Rating = reviews.Any()
                ? Math.Round((decimal)reviews.Average(x => x.Rating), 2)
                : 0;

            _context.SaveChanges();
        }
    }
}