using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class AdminProductController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IActivityLogService _activityLogService;

        private static readonly string[] AllowedImageExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif"
        };

        public AdminProductController(
            KitaShopContext context,
            IWebHostEnvironment environment,
            IActivityLogService activityLogService)
        {
            _context = context;
            _environment = environment;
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

        public IActionResult Index(string? keyword, int? categoryId, string? status)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var query = _context.Products
                .Include(x => x.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Name.Contains(keyword) ||
                    x.Slug.Contains(keyword));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(x => x.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x => x.Status == status);
            }

            var products = query
                .OrderByDescending(x => x.CreatedDate)
                .ToList();

            ViewBag.Categories = new SelectList(
                _context.Categories.OrderBy(x => x.Name).ToList(),
                "Id",
                "Name"
            );

            ViewBag.Keyword = keyword;
            ViewBag.CategoryId = categoryId;
            ViewBag.Status = status;
            ViewBag.CurrentUrl = HttpContext.Request.Path + HttpContext.Request.QueryString;

            return View(products);
        }

        [HttpGet]
        public IActionResult Create(string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            LoadCategories();

            ViewBag.ReturnUrl = returnUrl;
            ViewBag.SubImages = "";
            ViewBag.ProductColors = new List<ProductColor>();
            ViewBag.Weights = "";
            ViewBag.Dimensions = "";

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Product model,
            string? returnUrl,
            IFormFile? uploadImage,
            List<IFormFile>? subImageFiles,
            string? subImages,
            List<string>? colorNames,
            List<int?>? colorOrders,
            List<int?>? colorStocks,
            List<string>? colorImages,
            string? weights,
            string? dimensions)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (_context.Products.Any(x => x.Slug == model.Slug))
            {
                ModelState.AddModelError("Slug", "Slug đã tồn tại.");
            }

            ValidateVariantDuplicates(colorNames, weights, dimensions);

            if (!ModelState.IsValid)
            {
                LoadCategories();

                ViewBag.ReturnUrl = returnUrl;
                ViewBag.SubImages = subImages;
                ViewBag.ProductColors = BuildColorRows(colorNames, colorOrders, colorStocks, colorImages);
                ViewBag.Weights = weights;
                ViewBag.Dimensions = dimensions;

                return View(model);
            }

            using var transaction = _context.Database.BeginTransaction();

            try
            {
                if (uploadImage != null && uploadImage.Length > 0)
                {
                    var folderName = "products";
                    var uploadFolder = GetProductUploadFolder();

                    var fileName = Guid.NewGuid() + Path.GetExtension(uploadImage.FileName);
                    var filePath = Path.Combine(uploadFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        uploadImage.CopyTo(stream);
                    }

                    model.Image = fileName;
                    model.ImageFolder = folderName;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(model.Image))
                    {
                        model.Image = "default.jpg";
                    }

                    model.ImageFolder = "products";
                }

                if (colorStocks != null && colorStocks.Any(x => x.HasValue))
                {
                    model.Stock = colorStocks
                        .Where(x => x.HasValue && x.Value > 0)
                        .Sum(x => x!.Value);
                }

                model.CreatedDate = DateTime.Now;
                model.Status = string.IsNullOrWhiteSpace(model.Status) ? "Active" : model.Status;

                _context.Products.Add(model);
                _context.SaveChanges();

                var uploadedSubImageMap = SaveSubImageFiles(subImageFiles);

                SaveExtraProductData(
                    model.Id,
                    subImages,
                    uploadedSubImageMap,
                    colorNames,
                    colorOrders,
                    colorStocks,
                    colorImages,
                    weights,
                    dimensions
                );

                RebuildProductVariants(model.Id);

                await _activityLogService.LogAsync(
                    "Create",
                    "Quản lý sản phẩm",
                    "Product",
                    model.Id,
                    $"Thêm sản phẩm: {model.Name}"
                );

                transaction.Commit();

                TempData["Success"] = "Thêm sản phẩm thành công.";
                return RedirectBack(returnUrl);
            }
            catch (DbUpdateException ex)
            {
                transaction.Rollback();

                LoadCategories();

                ViewBag.ReturnUrl = returnUrl;
                ViewBag.SubImages = subImages;
                ViewBag.ProductColors = BuildColorRows(colorNames, colorOrders, colorStocks, colorImages);
                ViewBag.Weights = weights;
                ViewBag.Dimensions = dimensions;

                ModelState.AddModelError("", GetFriendlyDbMessage(ex));
                return View(model);
            }
            catch
            {
                transaction.Rollback();

                LoadCategories();

                ViewBag.ReturnUrl = returnUrl;
                ViewBag.SubImages = subImages;
                ViewBag.ProductColors = BuildColorRows(colorNames, colorOrders, colorStocks, colorImages);
                ViewBag.Weights = weights;
                ViewBag.Dimensions = dimensions;

                ModelState.AddModelError("", "Có lỗi xảy ra khi lưu sản phẩm. Vui lòng kiểm tra lại dữ liệu.");
                return View(model);
            }
        }

        [HttpGet]
        public IActionResult Edit(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var product = _context.Products.FirstOrDefault(x => x.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            LoadCategories();

            ViewBag.ReturnUrl = returnUrl;

            ViewBag.SubImages = string.Join(", ",
                _context.ProductImages
                    .Where(x => x.ProductId == id)
                    .OrderBy(x => x.SortOrder)
                    .Select(x => x.Image)
                    .ToList());

            ViewBag.ProductColors = _context.ProductColors
                .Where(x => x.ProductId == id)
                .OrderBy(x => x.SortOrder)
                .ToList();

            ViewBag.Weights = string.Join(", ",
                _context.ProductWeights
                    .Where(x => x.ProductId == id)
                    .OrderBy(x => x.SortOrder)
                    .Select(x => x.WeightValue)
                    .ToList());

            ViewBag.Dimensions = string.Join(", ",
                _context.ProductDimensions
                    .Where(x => x.ProductId == id)
                    .OrderBy(x => x.SortOrder)
                    .Select(x => x.DimensionValue)
                    .ToList());

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Product model,
            string? returnUrl,
            IFormFile? uploadImage,
            string? subImages,
            List<IFormFile>? subImageFiles,
            List<string>? colorNames,
            List<int?>? colorOrders,
            List<int?>? colorStocks,
            List<string>? colorImages,
            string? weights,
            string? dimensions)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var product = _context.Products.FirstOrDefault(x => x.Id == model.Id);

            if (product == null)
            {
                return NotFound();
            }

            if (_context.Products.Any(x => x.Slug == model.Slug && x.Id != model.Id))
            {
                ModelState.AddModelError("Slug", "Slug đã tồn tại.");
            }

            ValidateVariantDuplicates(colorNames, weights, dimensions);

            if (!ModelState.IsValid)
            {
                LoadCategories();

                ViewBag.ReturnUrl = returnUrl;
                ViewBag.SubImages = subImages;
                ViewBag.ProductColors = BuildColorRows(colorNames, colorOrders, colorStocks, colorImages);
                ViewBag.Weights = weights;
                ViewBag.Dimensions = dimensions;

                return View(model);
            }

            using var transaction = _context.Database.BeginTransaction();

            try
            {
                product.Name = model.Name;
                product.Slug = model.Slug;
                product.Price = model.Price;
                product.OldPrice = model.OldPrice;
                product.Description = model.Description;
                product.Detail = model.Detail;
                product.Specification = model.Specification;
                product.Usage = model.Usage;
                product.Note = model.Note;
                product.IsFeatured = model.IsFeatured;
                product.IsNew = model.IsNew;
                product.IsSale = model.IsSale;
                product.Status = model.Status;
                product.CategoryId = model.CategoryId;
                product.ImageFolder = "products";
                product.UpdatedDate = DateTime.Now;

                if (colorStocks != null && colorStocks.Any(x => x.HasValue))
                {
                    product.Stock = colorStocks
                        .Where(x => x.HasValue && x.Value > 0)
                        .Sum(x => x!.Value);
                }
                else
                {
                    product.Stock = model.Stock;
                }

                if (uploadImage != null && uploadImage.Length > 0)
                {
                    var folderName = "products";
                    var uploadFolder = GetProductUploadFolder();

                    var fileName = Guid.NewGuid() + Path.GetExtension(uploadImage.FileName);
                    var filePath = Path.Combine(uploadFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        uploadImage.CopyTo(stream);
                    }

                    product.Image = fileName;
                    product.ImageFolder = folderName;
                }

                _context.SaveChanges();

                var oldImages = _context.ProductImages
                    .Where(x => x.ProductId == product.Id)
                    .ToList();

                var oldColors = _context.ProductColors
                    .Where(x => x.ProductId == product.Id)
                    .ToList();

                var oldWeights = _context.ProductWeights
                    .Where(x => x.ProductId == product.Id)
                    .ToList();

                var oldDimensions = _context.ProductDimensions
                    .Where(x => x.ProductId == product.Id)
                    .ToList();

                if (oldImages.Any())
                {
                    _context.ProductImages.RemoveRange(oldImages);
                }

                if (oldColors.Any())
                {
                    _context.ProductColors.RemoveRange(oldColors);
                }

                if (oldWeights.Any())
                {
                    _context.ProductWeights.RemoveRange(oldWeights);
                }

                if (oldDimensions.Any())
                {
                    _context.ProductDimensions.RemoveRange(oldDimensions);
                }

                _context.SaveChanges();

                var uploadedSubImageMap = SaveSubImageFiles(subImageFiles);

                SaveExtraProductData(
                    product.Id,
                    subImages,
                    uploadedSubImageMap,
                    colorNames,
                    colorOrders,
                    colorStocks,
                    colorImages,
                    weights,
                    dimensions
                );

                RebuildProductVariants(product.Id);

                await _activityLogService.LogAsync(
                    "Update",
                    "Quản lý sản phẩm",
                    "Product",
                    product.Id,
                    $"Cập nhật sản phẩm: {product.Name}"
                );

                transaction.Commit();

                TempData["Success"] = "Cập nhật sản phẩm thành công.";
                return RedirectBack(returnUrl);
            }
            catch (DbUpdateException ex)
            {
                transaction.Rollback();

                LoadCategories();

                ViewBag.ReturnUrl = returnUrl;
                ViewBag.SubImages = subImages;
                ViewBag.ProductColors = BuildColorRows(colorNames, colorOrders, colorStocks, colorImages);
                ViewBag.Weights = weights;
                ViewBag.Dimensions = dimensions;

                ModelState.AddModelError("", GetFriendlyDbMessage(ex));
                return View(model);
            }
            catch
            {
                transaction.Rollback();

                LoadCategories();

                ViewBag.ReturnUrl = returnUrl;
                ViewBag.SubImages = subImages;
                ViewBag.ProductColors = BuildColorRows(colorNames, colorOrders, colorStocks, colorImages);
                ViewBag.Weights = weights;
                ViewBag.Dimensions = dimensions;

                ModelState.AddModelError("", "Có lỗi xảy ra khi cập nhật sản phẩm. Vui lòng kiểm tra lại dữ liệu.");
                return View(model);
            }
        }

        public IActionResult Detail(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var product = _context.Products
                .Include(x => x.Category)
                .FirstOrDefault(x => x.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            ViewBag.ReturnUrl = returnUrl;

            ViewBag.ProductImages = _context.ProductImages
                .Where(x => x.ProductId == id)
                .ToList();

            ViewBag.ProductColors = _context.ProductColors
                .Where(x => x.ProductId == id)
                .OrderBy(x => x.SortOrder)
                .ToList();

            ViewBag.ProductWeights = _context.ProductWeights
                .Where(x => x.ProductId == id)
                .OrderBy(x => x.SortOrder)
                .ToList();

            ViewBag.ProductDimensions = _context.ProductDimensions
                .Where(x => x.ProductId == id)
                .OrderBy(x => x.SortOrder)
                .ToList();

            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var product = _context.Products.FirstOrDefault(x => x.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            product.Status = "Inactive";
            product.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Hide",
                "Quản lý sản phẩm",
                "Product",
                product.Id,
                $"Ẩn sản phẩm: {product.Name}"
            );

            TempData["Success"] = "Đã ẩn sản phẩm.";
            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id, string? returnUrl = null)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var product = _context.Products.FirstOrDefault(x => x.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            product.Status = "Active";
            product.UpdatedDate = DateTime.Now;

            _context.SaveChanges();

            await _activityLogService.LogAsync(
                "Restore",
                "Quản lý sản phẩm",
                "Product",
                product.Id,
                $"Khôi phục sản phẩm: {product.Name}"
            );

            TempData["Success"] = "Đã khôi phục sản phẩm.";
            return RedirectBack(returnUrl);
        }

        private void LoadCategories()
        {
            ViewBag.Categories = new SelectList(
                _context.Categories.OrderBy(x => x.Name).ToList(),
                "Id",
                "Name"
            );
        }

        private void ValidateVariantDuplicates(List<string>? colorNames, string? weights, string? dimensions)
        {
            var duplicateColor = FindDuplicateColor(colorNames);

            if (!string.IsNullOrWhiteSpace(duplicateColor))
            {
                ModelState.AddModelError("", $"Màu '{duplicateColor}' đang bị nhập trùng. Mỗi màu chỉ được nhập một lần.");
            }

            var duplicateWeight = FindDuplicateCsvValue(weights);

            if (!string.IsNullOrWhiteSpace(duplicateWeight))
            {
                ModelState.AddModelError("", $"Trọng lượng '{duplicateWeight}' đang bị nhập trùng.");
            }

            var duplicateDimension = FindDuplicateCsvValue(dimensions);

            if (!string.IsNullOrWhiteSpace(duplicateDimension))
            {
                ModelState.AddModelError("", $"Kích thước '{duplicateDimension}' đang bị nhập trùng.");
            }
        }

        private string? FindDuplicateColor(List<string>? colorNames)
        {
            if (colorNames == null || !colorNames.Any())
            {
                return null;
            }

            var duplicate = colorNames
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(g => g.Count() > 1);

            return duplicate?.Key;
        }

        private string? FindDuplicateCsvValue(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var duplicate = raw
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .GroupBy(x => x, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault(g => g.Count() > 1);

            return duplicate?.Key;
        }

        private string GetFriendlyDbMessage(DbUpdateException ex)
        {
            if (ex.InnerException is SqlException sqlEx &&
                (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                var msg = sqlEx.Message;

                if (msg.Contains("UX_ProductColors_Product_ColorName"))
                {
                    return "Màu sắc đang bị trùng. Mỗi sản phẩm chỉ được có một màu với cùng tên.";
                }

                if (msg.Contains("UX_ProductWeights_Product_WeightValue"))
                {
                    return "Trọng lượng đang bị trùng. Mỗi sản phẩm chỉ được có một giá trị trọng lượng duy nhất.";
                }

                if (msg.Contains("UX_ProductDimensions_Product_DimensionValue"))
                {
                    return "Kích thước đang bị trùng. Mỗi sản phẩm chỉ được có một giá trị kích thước duy nhất.";
                }

                if (msg.Contains("UX_Products_Slug"))
                {
                    return "Slug đã tồn tại. Vui lòng nhập slug khác.";
                }
            }

            return "Không thể lưu dữ liệu do bị trùng thông tin. Vui lòng kiểm tra lại.";
        }

        private string GetProductUploadFolder()
        {
            var webRoot = _environment.WebRootPath;

            if (string.IsNullOrWhiteSpace(webRoot))
            {
                webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            }

            var uploadFolder = Path.Combine(webRoot, "products");

            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            return uploadFolder;
        }

        private Dictionary<string, string> SaveSubImageFiles(List<IFormFile>? files)
        {
            var savedNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (files == null || !files.Any())
            {
                return savedNames;
            }

            var uploadFolder = GetProductUploadFolder();

            foreach (var file in files)
            {
                if (file == null || file.Length == 0)
                {
                    continue;
                }

                var originalFileName = Path.GetFileName(file.FileName);
                var originalKey = NormalizeProductImageName(originalFileName);

                if (string.IsNullOrWhiteSpace(originalFileName) || string.IsNullOrWhiteSpace(originalKey))
                {
                    continue;
                }

                var extension = Path.GetExtension(originalFileName).ToLowerInvariant();

                if (!AllowedImageExtensions.Contains(extension))
                {
                    continue;
                }

                var cleanFileName = CleanFileName(originalFileName);

                if (string.IsNullOrWhiteSpace(cleanFileName))
                {
                    cleanFileName = "sub-image" + extension;
                }

                var finalFileName = GetAvailableFileName(uploadFolder, cleanFileName);
                var filePath = Path.Combine(uploadFolder, finalFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    file.CopyTo(stream);
                }

                savedNames[originalKey] = finalFileName;
            }

            return savedNames;
        }

        private string CleanFileName(string fileName)
        {
            var invalidChars = Path.GetInvalidFileNameChars();

            var cleaned = new string(
                fileName
                    .Where(ch => !invalidChars.Contains(ch))
                    .ToArray()
            );

            return cleaned.Trim();
        }

        private string GetAvailableFileName(string folderPath, string fileName)
        {
            var safeFileName = Path.GetFileName(fileName);

            if (!System.IO.File.Exists(Path.Combine(folderPath, safeFileName)))
            {
                return safeFileName;
            }

            var nameWithoutExtension = Path.GetFileNameWithoutExtension(safeFileName);
            var extension = Path.GetExtension(safeFileName);
            string finalFileName;

            do
            {
                var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
                finalFileName = $"{nameWithoutExtension}-{suffix}{extension}";
            }
            while (System.IO.File.Exists(Path.Combine(folderPath, finalFileName)));

            return finalFileName;
        }

        private string? NormalizeProductImageName(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            var value = raw.Trim().Replace("\\", "/");

            if (value.StartsWith("/products/", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring("/products/".Length);
            }
            else if (value.StartsWith("products/", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring("products/".Length);
            }

            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        private string? GetImageNameWithUploadMap(
            string? raw,
            Dictionary<string, string>? uploadedImageMap)
        {
            var normalized = NormalizeProductImageName(raw);

            if (string.IsNullOrWhiteSpace(normalized))
            {
                return null;
            }

            if (uploadedImageMap != null &&
                uploadedImageMap.TryGetValue(normalized, out var savedName))
            {
                return savedName;
            }

            return normalized;
        }

        private List<ProductColor> BuildColorRows(
            List<string>? colorNames,
            List<int?>? colorOrders,
            List<int?>? colorStocks,
            List<string>? colorImages,
            Dictionary<string, string>? uploadedImageMap = null)
        {
            var result = new List<ProductColor>();

            var max = new[]
            {
                colorNames?.Count ?? 0,
                colorOrders?.Count ?? 0,
                colorStocks?.Count ?? 0,
                colorImages?.Count ?? 0
            }.Max();

            for (int i = 0; i < max; i++)
            {
                var name = colorNames != null && i < colorNames.Count
                    ? colorNames[i]?.Trim()
                    : "";

                var order = colorOrders != null && i < colorOrders.Count
                    ? colorOrders[i]
                    : null;

                var stock = colorStocks != null && i < colorStocks.Count
                    ? colorStocks[i]
                    : null;

                var image = colorImages != null && i < colorImages.Count
                    ? GetImageNameWithUploadMap(colorImages[i], uploadedImageMap)
                    : null;

                if (string.IsNullOrWhiteSpace(name) &&
                    string.IsNullOrWhiteSpace(image) &&
                    !order.HasValue &&
                    !stock.HasValue)
                {
                    continue;
                }

                result.Add(new ProductColor
                {
                    ColorName = name ?? "",
                    PreviewImage = image,
                    ColorStock = stock.HasValue && stock.Value > 0 ? stock.Value : 0,
                    IsActive = true,
                    SortOrder = order.HasValue && order.Value > 0 ? order.Value : (i + 1)
                });
            }

            return result;
        }

        private void SaveExtraProductData(
            int productId,
            string? subImages,
            Dictionary<string, string>? uploadedSubImageMap,
            List<string>? colorNames,
            List<int?>? colorOrders,
            List<int?>? colorStocks,
            List<string>? colorImages,
            string? weights,
            string? dimensions)
        {
            var imageList = new List<string>();

            if (!string.IsNullOrWhiteSpace(subImages))
            {
                imageList = subImages
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => GetImageNameWithUploadMap(x, uploadedSubImageMap))
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x!)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            if (uploadedSubImageMap != null && uploadedSubImageMap.Any())
            {
                foreach (var uploadedImage in uploadedSubImageMap.Values)
                {
                    if (!imageList.Contains(uploadedImage, StringComparer.OrdinalIgnoreCase))
                    {
                        imageList.Add(uploadedImage);
                    }
                }
            }

            int imageSortOrder = 1;

            foreach (var image in imageList)
            {
                _context.ProductImages.Add(new ProductImage
                {
                    ProductId = productId,
                    Image = image,
                    SortOrder = imageSortOrder++
                });
            }

            var colors = BuildColorRows(
                colorNames,
                colorOrders,
                colorStocks,
                colorImages,
                uploadedSubImageMap
            );

            foreach (var color in colors)
            {
                _context.ProductColors.Add(new ProductColor
                {
                    ProductId = productId,
                    ColorName = color.ColorName,
                    PreviewImage = color.PreviewImage,
                    ColorStock = color.ColorStock,
                    IsActive = true,
                    SortOrder = color.SortOrder
                });
            }

            if (!string.IsNullOrWhiteSpace(weights))
            {
                var weightList = weights
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                int sortOrder = 1;

                foreach (var weight in weightList)
                {
                    _context.ProductWeights.Add(new ProductWeight
                    {
                        ProductId = productId,
                        WeightValue = weight,
                        IsActive = true,
                        SortOrder = sortOrder++
                    });
                }
            }

            if (!string.IsNullOrWhiteSpace(dimensions))
            {
                var dimensionList = dimensions
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => x.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                int sortOrder = 1;

                foreach (var dimension in dimensionList)
                {
                    _context.ProductDimensions.Add(new ProductDimension
                    {
                        ProductId = productId,
                        DimensionValue = dimension,
                        IsActive = true,
                        SortOrder = sortOrder++
                    });
                }
            }

            _context.SaveChanges();
        }

        private void RebuildProductVariants(int productId)
        {
            var product = _context.Products.FirstOrDefault(x => x.Id == productId);

            if (product == null)
            {
                return;
            }

            var colors = _context.ProductColors
                .Where(x => x.ProductId == productId && x.IsActive)
                .OrderBy(x => x.SortOrder)
                .Select(x => new
                {
                    ColorName = x.ColorName.Trim(),
                    ColorStock = x.ColorStock
                })
                .ToList();

            var weights = _context.ProductWeights
                .Where(x => x.ProductId == productId && x.IsActive)
                .OrderBy(x => x.SortOrder)
                .Select(x => x.WeightValue.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();

            var dimensions = _context.ProductDimensions
                .Where(x => x.ProductId == productId && x.IsActive)
                .OrderBy(x => x.SortOrder)
                .Select(x => x.DimensionValue.Trim())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();

            if (!colors.Any())
            {
                colors.Add(new
                {
                    ColorName = "",
                    ColorStock = 0
                });
            }

            if (!weights.Any())
            {
                weights.Add("");
            }

            if (!dimensions.Any())
            {
                dimensions.Add("");
            }

            var existingVariants = _context.ProductVariants
                .Where(x => x.ProductId == productId)
                .ToList();

            var validKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var color in colors)
            {
                foreach (var weight in weights)
                {
                    foreach (var dimension in dimensions)
                    {
                        string colorName = NormalizeVariantValue(color.ColorName);
                        string weightName = NormalizeVariantValue(weight);
                        string dimensionName = NormalizeVariantValue(dimension);

                        string key = BuildVariantKey(productId, colorName, weightName, dimensionName);
                        validKeys.Add(key);

                        var existing = existingVariants.FirstOrDefault(x =>
                            BuildVariantKey(x.ProductId, x.ColorName, x.WeightName, x.DimensionName) == key);

                        if (existing != null)
                        {
                            existing.ColorName = colorName;
                            existing.WeightName = weightName;
                            existing.DimensionName = dimensionName;
                            existing.IsActive = true;
                            existing.UpdatedDate = DateTime.Now;
                        }
                        else
                        {
                            int initialStock = GetInitialVariantStock(
                                product,
                                colorName,
                                weightName,
                                dimensionName,
                                color.ColorStock
                            );

                            _context.ProductVariants.Add(new ProductVariant
                            {
                                ProductId = productId,
                                ColorName = colorName,
                                WeightName = weightName,
                                DimensionName = dimensionName,
                                Stock = initialStock,
                                IsActive = true,
                                CreatedDate = DateTime.Now
                            });
                        }
                    }
                }
            }

            foreach (var variant in existingVariants)
            {
                string key = BuildVariantKey(
                    variant.ProductId,
                    variant.ColorName,
                    variant.WeightName,
                    variant.DimensionName
                );

                if (!validKeys.Contains(key))
                {
                    variant.IsActive = false;
                    variant.UpdatedDate = DateTime.Now;
                }
            }

            _context.SaveChanges();

            SyncProductStockFromVariants(productId);
            SyncProductColorStockFromVariants(productId);

            _context.SaveChanges();
        }

        private int GetInitialVariantStock(
            Product product,
            string colorName,
            string weightName,
            string dimensionName,
            int colorStock)
        {
            bool hasColor = !string.IsNullOrWhiteSpace(colorName);
            bool hasWeight = !string.IsNullOrWhiteSpace(weightName);
            bool hasDimension = !string.IsNullOrWhiteSpace(dimensionName);

            if (!hasColor && !hasWeight && !hasDimension)
            {
                return product.Stock;
            }

            if (hasColor && !hasWeight && !hasDimension)
            {
                return colorStock;
            }

            return 0;
        }

        private void SyncProductStockFromVariants(int productId)
        {
            var product = _context.Products.FirstOrDefault(x => x.Id == productId);

            if (product == null)
            {
                return;
            }

            product.Stock = _context.ProductVariants
                .Where(x => x.ProductId == productId && x.IsActive)
                .Sum(x => x.Stock);

            product.UpdatedDate = DateTime.Now;
        }

        private void SyncProductColorStockFromVariants(int productId)
        {
            var colors = _context.ProductColors
                .Where(x => x.ProductId == productId)
                .ToList();

            foreach (var color in colors)
            {
                color.ColorStock = _context.ProductVariants
                    .Where(x =>
                        x.ProductId == productId &&
                        x.ColorName == color.ColorName &&
                        x.IsActive)
                    .Sum(x => x.Stock);
            }
        }

        private string NormalizeVariantValue(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? ""
                : value.Trim();
        }

        private string BuildVariantKey(
            int productId,
            string? colorName,
            string? weightName,
            string? dimensionName)
        {
            return string.Join("|",
                productId,
                NormalizeVariantValue(colorName).ToLowerInvariant(),
                NormalizeVariantValue(weightName).ToLowerInvariant(),
                NormalizeVariantValue(dimensionName).ToLowerInvariant()
            );
        }
    }
}