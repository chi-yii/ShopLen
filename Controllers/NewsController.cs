using Microsoft.AspNetCore.Mvc;
using KitaShop.Data;

namespace KitaShop.Controllers
{
    public class NewsController : Controller
    {
        private readonly KitaShopContext _context;

        public NewsController(KitaShopContext context)
        {
            _context = context;
        }

        public IActionResult Index(string? keyword, string? category, int page = 1)
        {
            int pageSize = 6;

            if (page < 1)
            {
                page = 1;
            }

            var query = _context.News.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Title.Contains(keyword) ||
                    x.Description.Contains(keyword) ||
                    x.Content.Contains(keyword));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                category = category.Trim();

                query = query.Where(x =>
                    x.Category != null &&
                    x.Category == category);
            }

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var newsList = query
                .OrderByDescending(x => x.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.Category = category;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            ViewBag.Categories = _context.News
                .Where(x => x.Category != null && x.Category != "")
                .Select(x => x.Category!)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            return View(newsList);
        }

        // URL đẹp:
        // /tin-tuc/huong-dan-mua-hang
        [HttpGet("tin-tuc/{slug}")]
        public IActionResult Detail(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return NotFound();
            }

            var news = _context.News.FirstOrDefault(x => x.Slug == slug);

            if (news == null)
            {
                return NotFound();
            }

            LoadNewsSideData(news.Id, news.Category);

            return View(news);
        }

        // Link cũ:
        // /News/Detail/1006
        // Tự chuyển sang link slug đẹp
        [HttpGet("News/Detail/{id:int}")]
        public IActionResult DetailOld(int id)
        {
            var news = _context.News.FirstOrDefault(x => x.Id == id);

            if (news == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(news.Slug))
            {
                return RedirectToActionPermanent(nameof(Detail), new { slug = news.Slug });
            }

            LoadNewsSideData(news.Id, news.Category);

            return View("Detail", news);
        }

        public IActionResult Category(string name)
        {
            return RedirectToAction(nameof(Index), new { category = name });
        }

        private void LoadNewsSideData(int currentNewsId, string? category)
        {
            ViewBag.RelatedNews = _context.News
                .Where(x => x.Id != currentNewsId &&
                            x.Category != null &&
                            category != null &&
                            x.Category == category)
                .OrderByDescending(x => x.CreatedDate)
                .Take(4)
                .ToList();

            ViewBag.LatestNews = _context.News
                .Where(x => x.Id != currentNewsId)
                .OrderByDescending(x => x.CreatedDate)
                .Take(4)
                .ToList();
        }
    }
}