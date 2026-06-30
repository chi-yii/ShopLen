using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KitaShop.Data;
using KitaShop.Models;
using KitaShop.ViewModels;

namespace KitaShop.Controllers
{
    public class ProductController : Controller
    {
        private readonly KitaShopContext _context;

        public ProductController(KitaShopContext context)
        {
            _context = context;
        }

        [HttpGet("san-pham")]
        [HttpGet("danh-muc/{categorySlug}")]
        public IActionResult Index(
            string? keyword,
            string? searchMode,
            int? categoryId,
            string? categorySlug,
            string? applicationSlug,
            string? sortOrder,
            bool? isSale,
            bool? isFeatured,
            bool? isNew,
            bool? inStock,
            decimal? minPrice,
            decimal? maxPrice,
            int page = 1)
        {
            int pageSize = 9;

            if (page < 1)
            {
                page = 1;
            }

            bool isGlobalSearch =
                string.Equals(searchMode, "global", StringComparison.OrdinalIgnoreCase);

            bool isCategorySearch =
                string.Equals(searchMode, "category", StringComparison.OrdinalIgnoreCase);

            // Header search là tìm toàn shop nên không giữ danh mục/ứng dụng cũ.
            if (isGlobalSearch)
            {
                categoryId = null;
                categorySlug = null;
                applicationSlug = null;
            }

            var query = _context.Products
                .Include(x => x.Category)
                .Where(x => x.Status == "Active")
                .AsQueryable();

            // Lọc theo danh mục ID
            if (categoryId.HasValue)
            {
                query = query.Where(x => x.CategoryId == categoryId.Value);
            }

            // Lọc theo slug danh mục
            if (!string.IsNullOrWhiteSpace(categorySlug))
            {
                categorySlug = categorySlug.Trim();

                var categoryGroups = new Dictionary<string, string[]>
{
    ["phu-kien-dan"] = new[]
    {
        "phu-kien-dan",
        "kim-moc",
        "dung-cu-dan-moc",
        "moc-khoa-handmade"
    },

    ["do-handmade"] = new[]
    {
        "do-handmade",
        "qua-tang-handmade",
        "thu-bong-moc-khoa-len",
        "hoa-len-bo-hoa",
        "thoi-trang-len",
        "do-trang-tri-handmade"
    }
};

                if (categoryGroups.ContainsKey(categorySlug))
                {
                    var slugs = categoryGroups[categorySlug];

                    query = query.Where(x =>
                        x.Category != null &&
                        slugs.Contains(x.Category.Slug));
                }
                else
                {
                    query = query.Where(x =>
                        x.Category != null &&
                        x.Category.Slug == categorySlug);
                }
            }

            // Lọc len theo ứng dụng.
            // Ví dụ URL: /san-pham?categorySlug=len-soi&applicationSlug=moc-thu-bong
            if (!string.IsNullOrWhiteSpace(applicationSlug))
            {
                applicationSlug = applicationSlug.Trim();

                query = query.Where(p =>
                    _context.ProductApplicationProducts.Any(pap =>
                        pap.ProductId == p.Id &&
                        pap.Application != null &&
                        pap.Application.Slug == applicationSlug &&
                        pap.Application.IsActive));
            }

            // Lọc sản phẩm sale
            if (isSale == true)
            {
                query = query.Where(x => x.IsSale || x.OldPrice > x.Price);
            }

            // Lọc sản phẩm nổi bật
            if (isFeatured == true)
            {
                query = query.Where(x => x.IsFeatured);
            }

            // Lọc sản phẩm mới
            if (isNew == true)
            {
                query = query.Where(x => x.IsNew);
            }

            // Lọc còn hàng
            if (inStock == true)
            {
                query = query.Where(x => x.Stock > 0);
            }

            // Lọc giá từ
            if (minPrice.HasValue)
            {
                query = query.Where(x => x.Price >= minPrice.Value);
            }

            // Lọc giá đến
            if (maxPrice.HasValue)
            {
                query = query.Where(x => x.Price <= maxPrice.Value);
            }

            // Tìm kiếm sau khi đã áp dụng danh mục/giá/trạng thái.
            // Header: tìm rộng toàn shop.
            // Sidebar/bộ lọc: tìm hẹp trong danh mục đang chọn.
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                bool hasCategoryFilter =
                    categoryId.HasValue ||
                    !string.IsNullOrWhiteSpace(categorySlug);

                bool searchWide =
                    isGlobalSearch ||
                    (!isCategorySearch && !hasCategoryFilter);

                query = ApplyKeywordFilter(query, keyword, searchWide);
            }

            // Sắp xếp
            query = sortOrder switch
            {
                "price_asc" => query.OrderBy(x => x.Price),
                "price_desc" => query.OrderByDescending(x => x.Price),
                "name_asc" => query.OrderBy(x => x.Name),
                "name_desc" => query.OrderByDescending(x => x.Name),
                "oldest" => query.OrderBy(x => x.CreatedDate),
                "rating" => query.OrderByDescending(x => x.Rating),
                "stock_desc" => query.OrderByDescending(x => x.Stock),
                _ => query.OrderByDescending(x => x.CreatedDate)
            };

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            var products = query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Categories = _context.Categories
                .OrderBy(x => x.Name)
                .ToList();

            ViewBag.Keyword = keyword;
            ViewBag.SearchMode = searchMode;
            ViewBag.CategoryId = categoryId;
            ViewBag.CategorySlug = categorySlug;
            ViewBag.ApplicationSlug = applicationSlug;
            ViewBag.SortOrder = sortOrder;
            ViewBag.IsSale = isSale;
            ViewBag.IsFeatured = isFeatured;
            ViewBag.IsNew = isNew;
            ViewBag.InStock = inStock;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;

            return View(products);
        }

        [HttpGet("san-pham/{slug}")]
        public IActionResult Detail(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
            {
                return NotFound();
            }

            var product = _context.Products
                .Include(x => x.Category)
                .FirstOrDefault(x => x.Slug == slug && x.Status == "Active");

            if (product == null)
            {
                return NotFound();
            }

            return ProductDetailView(product);
        }

        [HttpGet("Product/Detail/{id:int}")]
        [HttpGet("Product/Detail")]
        public IActionResult DetailOld(int id)
        {
            var product = _context.Products
                .Include(x => x.Category)
                .FirstOrDefault(x => x.Id == id && x.Status == "Active");

            if (product == null)
            {
                return NotFound();
            }

            if (!string.IsNullOrWhiteSpace(product.Slug))
            {
                return RedirectToActionPermanent(nameof(Detail), new { slug = product.Slug });
            }

            return ProductDetailView(product);
        }

        private IActionResult ProductDetailView(Product product)
        {
            int id = product.Id;

            var reviews = _context.Reviews
                .Include(x => x.User)
                .Where(x => x.ProductId == id)
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            int reviewCount = reviews.Count;

            decimal averageRatingDecimal = reviews.Any()
                ? Math.Round((decimal)reviews.Average(x => x.Rating), 2)
                : 0;

            if (product.ReviewCount != reviewCount || product.Rating != averageRatingDecimal)
            {
                product.ReviewCount = reviewCount;
                product.Rating = averageRatingDecimal;
                _context.SaveChanges();
            }
            else
            {
                product.ReviewCount = reviewCount;
                product.Rating = averageRatingDecimal;
            }

            var vm = new ProductDetailViewModel
            {
                Product = product,

                ProductImages = _context.ProductImages
                    .Where(x => x.ProductId == id)
                    .OrderBy(x => x.SortOrder)
                    .ToList(),

                Colors = _context.ProductColors
                    .Where(x => x.ProductId == id && x.IsActive)
                    .OrderBy(x => x.SortOrder)
                    .ToList(),

                Weights = _context.ProductWeights
                    .Where(x => x.ProductId == id && x.IsActive)
                    .OrderBy(x => x.SortOrder)
                    .ToList(),

                ProductVariants = _context.ProductVariants
                    .Where(x => x.ProductId == product.Id && x.IsActive)
                    .ToList(),

                Dimensions = _context.ProductDimensions
                    .Where(x => x.ProductId == id && x.IsActive)
                    .OrderBy(x => x.SortOrder)
                    .ToList(),

                RelatedProducts = _context.Products
                    .Where(x => x.CategoryId == product.CategoryId
                             && x.Id != id
                             && x.Status == "Active")
                    .OrderByDescending(x => x.IsFeatured)
                    .ThenByDescending(x => x.CreatedDate)
                    .Take(20)
                    .ToList(),

                Reviews = reviews,
                ReviewCount = reviewCount,
                AverageRating = (double)averageRatingDecimal
            };

            ViewBag.Reviews = reviews;

            bool canReview = false;
            bool alreadyReviewed = false;

            var role = HttpContext.Session.GetString("Role");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (role == "User" && userId.HasValue)
            {
                alreadyReviewed = _context.Reviews.Any(x =>
                    x.ProductId == id &&
                    x.UserId == userId.Value);

                canReview = _context.OrderDetails
                    .Join(_context.Orders,
                        od => od.OrderId,
                        o => o.Id,
                        (od, o) => new { od, o })
                    .Any(x =>
                        x.od.ProductId == id &&
                        x.o.UserId == userId.Value &&
                        x.o.OrderStatus == "Completed");

                if (alreadyReviewed)
                {
                    canReview = false;
                }
            }

            ViewBag.CanReview = canReview;
            ViewBag.AlreadyReviewed = alreadyReviewed;

            return View("Detail", vm);
        }

        private IActionResult RedirectToProductDetail(Product product)
        {
            if (!string.IsNullOrWhiteSpace(product.Slug))
            {
                return RedirectToAction(nameof(Detail), new { slug = product.Slug });
            }

            return RedirectToAction(nameof(DetailOld), new { id = product.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddReview(int productId, int rating, string comment)
        {
            var product = _context.Products
                .FirstOrDefault(x => x.Id == productId && x.Status == "Active");

            if (product == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            var role = HttpContext.Session.GetString("Role");
            var userId = HttpContext.Session.GetInt32("UserId");

            if (role != "User" || !userId.HasValue)
            {
                TempData["Error"] = "Bạn cần đăng nhập bằng tài khoản khách hàng để đánh giá.";
                return RedirectToProductDetail(product);
            }

            var hasBought = _context.OrderDetails
                .Join(_context.Orders,
                    od => od.OrderId,
                    o => o.Id,
                    (od, o) => new { od, o })
                .Any(x =>
                    x.od.ProductId == productId &&
                    x.o.UserId == userId.Value &&
                    x.o.OrderStatus == "Completed");

            if (!hasBought)
            {
                TempData["Error"] = "Chỉ khách đã mua và hoàn thành đơn hàng mới được đánh giá sản phẩm này.";
                return RedirectToProductDetail(product);
            }

            var alreadyReviewed = _context.Reviews.Any(x =>
                x.ProductId == productId &&
                x.UserId == userId.Value);

            if (alreadyReviewed)
            {
                TempData["Error"] = "Bạn đã đánh giá sản phẩm này rồi.";
                return RedirectToProductDetail(product);
            }

            if (rating < 1 || rating > 5)
            {
                TempData["Error"] = "Số sao đánh giá không hợp lệ.";
                return RedirectToProductDetail(product);
            }

            if (string.IsNullOrWhiteSpace(comment) || comment.Trim().Length < 10)
            {
                TempData["Error"] = "Nội dung đánh giá phải có ít nhất 10 ký tự.";
                return RedirectToProductDetail(product);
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
            return RedirectToProductDetail(product);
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

        public IActionResult Yarn(string? keyword, string? sortOrder)
        {
            var yarnCategory = _context.Categories
                .FirstOrDefault(x => x.Slug == "len-soi");

            if (yarnCategory == null)
            {
                return RedirectToAction(nameof(Index), new { keyword, sortOrder });
            }

            return RedirectToAction(nameof(Index), new
            {
                keyword,
                categorySlug = yarnCategory.Slug,
                sortOrder
            });
        }

        public IActionResult Accessory(string? keyword, string? sortOrder)
        {
            var accessoryCategory = _context.Categories
                .FirstOrDefault(x => x.Slug == "phu-kien-dan");

            if (accessoryCategory == null)
            {
                return RedirectToAction(nameof(Index), new { keyword, sortOrder });
            }

            return RedirectToAction(nameof(Index), new
            {
                keyword,
                categorySlug = accessoryCategory.Slug,
                sortOrder
            });
        }

        public IActionResult Sale(string? keyword, string? sortOrder)
        {
            return RedirectToAction(nameof(Index), new
            {
                keyword,
                sortOrder,
                isSale = true
            });
        }

        public IActionResult Featured(string? keyword, string? sortOrder)
        {
            return RedirectToAction(nameof(Index), new
            {
                keyword,
                sortOrder,
                isFeatured = true
            });
        }

        public IActionResult NewProducts(string? keyword, string? sortOrder)
        {
            return RedirectToAction(nameof(Index), new
            {
                keyword,
                sortOrder,
                isNew = true
            });
        }

        private IQueryable<Product> ApplyKeywordFilter(IQueryable<Product> query, string keyword, bool searchWide)
        {
            keyword = keyword.Trim();

            var terms = keyword
                .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();

            if (!terms.Any())
            {
                return query;
            }

            var matchedIds = new HashSet<int>();

            // Nếu máy báo lỗi collation "Vietnamese_100_CI_AI" không tồn tại,
            // đổi thành: SQL_Latin1_General_CP1_CI_AI
            const string searchCollation = "Vietnamese_100_CI_AI";

            foreach (var term in terms)
            {
                var searchText = EscapeLikeKeyword(term);
                var searchSlug = EscapeLikeKeyword(term.ToLower().Replace(" ", "-"));

                var likeText = $"%{searchText}%";
                var likeSlug = $"%{searchSlug}%";

                var idsQuery = searchWide
                    ? query.Where(x =>
                        EF.Functions.Like(EF.Functions.Collate(x.Name, searchCollation), likeText) ||
                        EF.Functions.Like(EF.Functions.Collate(x.Slug, searchCollation), likeSlug) ||
                        EF.Functions.Like(EF.Functions.Collate(x.Description, searchCollation), likeText) ||
                        (x.Detail != null &&
                            EF.Functions.Like(EF.Functions.Collate(x.Detail, searchCollation), likeText)) ||
                        (x.Specification != null &&
                            EF.Functions.Like(EF.Functions.Collate(x.Specification, searchCollation), likeText)) ||
                        (x.Usage != null &&
                            EF.Functions.Like(EF.Functions.Collate(x.Usage, searchCollation), likeText)) ||
                        (x.Note != null &&
                            EF.Functions.Like(EF.Functions.Collate(x.Note, searchCollation), likeText))
                    )
                    : query.Where(x =>
                        EF.Functions.Like(EF.Functions.Collate(x.Name, searchCollation), likeText) ||
                        EF.Functions.Like(EF.Functions.Collate(x.Slug, searchCollation), likeSlug)
                    );

                var ids = idsQuery
                    .Select(x => x.Id)
                    .ToList();

                foreach (var id in ids)
                {
                    matchedIds.Add(id);
                }
            }

            return query.Where(x => matchedIds.Contains(x.Id));
        }

        private static string EscapeLikeKeyword(string value)
        {
            return value
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("_", "[_]");
        }

        [HttpGet]
        public IActionResult SearchSuggestions(string? keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return Json(new List<object>());
            }

            keyword = keyword.Trim();

            var suggestionQuery = _context.Products
                .Where(x => x.Status == "Active")
                .AsQueryable();

            suggestionQuery = ApplyKeywordFilter(suggestionQuery, keyword, searchWide: true);

            var results = suggestionQuery
                .OrderByDescending(x => x.IsFeatured)
                .ThenBy(x => x.Name)
                .Take(8)
                .Select(x => new
                {
                    id = x.Id,
                    slug = x.Slug,
                    name = x.Name,
                    price = x.Price,
                    image = "/" + x.ImageFolder + "/" + x.Image,
                    url = !string.IsNullOrWhiteSpace(x.Slug)
                        ? "/san-pham/" + x.Slug
                        : "/Product/Detail/" + x.Id
                })
                .ToList();

            return Json(results);
        }
    }
}
