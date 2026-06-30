using KitaShop.Data;
using KitaShop.Extensions;
using KitaShop.Models;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class CartController : Controller
    {
        private readonly KitaShopContext _context;
        private const string CartSessionKey = "Cart";

        public CartController(KitaShopContext context)
        {
            _context = context;
        }

        private bool IsAdminOrStaff()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin" || role == "Staff";
        }

        private bool CanUseCart()
        {
            return !IsAdminOrStaff();
        }

        private string NormalizeVariantValue(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? "" : value.Trim();
        }

        private bool IsSameVariant(
            CartItemViewModel item,
            int productId,
            string? selectedColor,
            string? selectedWeight,
            string? selectedDimension)
        {
            return item.ProductId == productId
                && NormalizeVariantValue(item.SelectedColor)
                    .Equals(NormalizeVariantValue(selectedColor), StringComparison.OrdinalIgnoreCase)
                && NormalizeVariantValue(item.SelectedWeight)
                    .Equals(NormalizeVariantValue(selectedWeight), StringComparison.OrdinalIgnoreCase)
                && NormalizeVariantValue(item.SelectedDimension)
                    .Equals(NormalizeVariantValue(selectedDimension), StringComparison.OrdinalIgnoreCase);
        }

        private List<ProductVariant> GetActiveVariants(int productId)
        {
            return _context.ProductVariants
                .Where(x => x.ProductId == productId && x.IsActive)
                .ToList();
        }

        private bool HasColorOptions(List<ProductVariant> variants)
        {
            return variants.Any(x => !string.IsNullOrWhiteSpace(x.ColorName));
        }

        private bool HasWeightOptions(List<ProductVariant> variants)
        {
            return variants.Any(x => !string.IsNullOrWhiteSpace(x.WeightName));
        }

        private bool HasDimensionOptions(List<ProductVariant> variants)
        {
            return variants.Any(x => !string.IsNullOrWhiteSpace(x.DimensionName));
        }

        private bool HasValidVariantValue(
            List<ProductVariant> variants,
            Func<ProductVariant, string?> selector,
            string selectedValue)
        {
            return variants.Any(x =>
                NormalizeVariantValue(selector(x))
                    .Equals(selectedValue, StringComparison.OrdinalIgnoreCase));
        }

        private ProductVariant? FindProductVariant(
            int productId,
            string? selectedColor,
            string? selectedWeight,
            string? selectedDimension)
        {
            var variants = GetActiveVariants(productId);

            if (!variants.Any())
            {
                return null;
            }

            var hasColorOptions = HasColorOptions(variants);
            var hasWeightOptions = HasWeightOptions(variants);
            var hasDimensionOptions = HasDimensionOptions(variants);

            string colorName = NormalizeVariantValue(selectedColor);
            string weightName = NormalizeVariantValue(selectedWeight);
            string dimensionName = NormalizeVariantValue(selectedDimension);

            return variants.FirstOrDefault(x =>
                (!hasColorOptions ||
                    NormalizeVariantValue(x.ColorName)
                        .Equals(colorName, StringComparison.OrdinalIgnoreCase)) &&

                (!hasWeightOptions ||
                    NormalizeVariantValue(x.WeightName)
                        .Equals(weightName, StringComparison.OrdinalIgnoreCase)) &&

                (!hasDimensionOptions ||
                    NormalizeVariantValue(x.DimensionName)
                        .Equals(dimensionName, StringComparison.OrdinalIgnoreCase)));
        }

        private bool ValidateSelectedOptions(
            Product product,
            List<ProductVariant> variants,
            ref string? selectedColor,
            ref string? selectedWeight,
            ref string? selectedDimension,
            string actionText)
        {
            var hasColorOptions = HasColorOptions(variants);
            var hasWeightOptions = HasWeightOptions(variants);
            var hasDimensionOptions = HasDimensionOptions(variants);

            selectedColor = NormalizeVariantValue(selectedColor);
            selectedWeight = NormalizeVariantValue(selectedWeight);
            selectedDimension = NormalizeVariantValue(selectedDimension);

            // Sản phẩm không có màu/trọng lượng/kích thước thì không được bắt chọn trường đó.
            if (!hasColorOptions) selectedColor = "";
            if (!hasWeightOptions) selectedWeight = "";
            if (!hasDimensionOptions) selectedDimension = "";

            if (hasColorOptions && string.IsNullOrWhiteSpace(selectedColor))
            {
                TempData["Error"] = $"Vui lòng chọn màu sắc trước khi {actionText}.";
                return false;
            }

            if (hasWeightOptions && string.IsNullOrWhiteSpace(selectedWeight))
            {
                TempData["Error"] = $"Vui lòng chọn trọng lượng trước khi {actionText}.";
                return false;
            }

            if (hasDimensionOptions && string.IsNullOrWhiteSpace(selectedDimension))
            {
                TempData["Error"] = $"Vui lòng chọn kích thước trước khi {actionText}.";
                return false;
            }

            if (hasColorOptions &&
                !string.IsNullOrWhiteSpace(selectedColor) &&
                !HasValidVariantValue(variants, x => x.ColorName, selectedColor))
            {
                TempData["Error"] = "Màu sắc sản phẩm không hợp lệ.";
                return false;
            }

            if (hasWeightOptions &&
                !string.IsNullOrWhiteSpace(selectedWeight) &&
                !HasValidVariantValue(variants, x => x.WeightName, selectedWeight))
            {
                TempData["Error"] = "Trọng lượng sản phẩm không hợp lệ.";
                return false;
            }

            if (hasDimensionOptions &&
                !string.IsNullOrWhiteSpace(selectedDimension) &&
                !HasValidVariantValue(variants, x => x.DimensionName, selectedDimension))
            {
                TempData["Error"] = "Kích thước sản phẩm không hợp lệ.";
                return false;
            }

            return true;
        }

        private string GetVariantText(
            string? selectedColor,
            string? selectedWeight,
            string? selectedDimension)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(selectedColor))
            {
                parts.Add($"màu {selectedColor}");
            }

            if (!string.IsNullOrWhiteSpace(selectedWeight))
            {
                parts.Add($"trọng lượng {selectedWeight}");
            }

            if (!string.IsNullOrWhiteSpace(selectedDimension))
            {
                parts.Add($"kích thước {selectedDimension}");
            }

            return parts.Any() ? string.Join(", ", parts) : "mặc định";
        }

        private string GetProductImageUrl(Product product, string? selectedColor)
        {
            if (!string.IsNullOrWhiteSpace(selectedColor))
            {
                var color = _context.ProductColors.FirstOrDefault(x =>
                    x.ProductId == product.Id &&
                    x.IsActive &&
                    x.ColorName == selectedColor);

                if (color != null && !string.IsNullOrWhiteSpace(color.PreviewImage))
                {
                    return "/products/" + color.PreviewImage;
                }
            }

            return "/" + product.ImageFolder + "/" + product.Image;
        }

        private IActionResult RedirectToProductDetail(Product product)
        {
            if (!string.IsNullOrWhiteSpace(product.Slug))
            {
                return RedirectToAction("Detail", "Product", new { slug = product.Slug });
            }

            return RedirectToAction("DetailOld", "Product", new { id = product.Id });
        }

        private List<CartItemViewModel> GetCart()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId.HasValue)
            {
                var dbCart = _context.Carts
                    .FirstOrDefault(x => x.UserId == userId.Value);

                if (dbCart == null)
                {
                    HttpContext.Session.SetInt32("CartCount", 0);
                    return new List<CartItemViewModel>();
                }

                var items = _context.CartItems
                    .Include(x => x.Product)
                    .Where(x => x.CartId == dbCart.Id)
                    .Select(x => new CartItemViewModel
                    {
                        ProductId = x.ProductId,
                        ProductName = x.Product != null ? x.Product.Name : "",
                        Price = x.Product != null ? x.Product.Price : 0,
                        Quantity = x.Quantity,
                        ImageUrl = x.Product != null
                            ? "/" + x.Product.ImageFolder + "/" + x.Product.Image
                            : "",
                        SelectedColor = x.SelectedColor,
                        SelectedWeight = x.SelectedWeight,
                        SelectedDimension = x.SelectedDimension
                    })
                    .ToList();

                foreach (var item in items)
                {
                    var product = _context.Products.FirstOrDefault(x => x.Id == item.ProductId);

                    if (product != null)
                    {
                        item.ImageUrl = GetProductImageUrl(product, item.SelectedColor);
                    }
                }

                HttpContext.Session.SetInt32("CartCount", items.Count);
                return items;
            }

            var cart = HttpContext.Session.GetObject<List<CartItemViewModel>>(CartSessionKey)
                       ?? new List<CartItemViewModel>();

            HttpContext.Session.SetInt32("CartCount", cart.Count);
            return cart;
        }

        private void SaveCart(List<CartItemViewModel> cart)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId.HasValue)
            {
                var dbCart = _context.Carts
                    .FirstOrDefault(x => x.UserId == userId.Value);

                if (dbCart == null)
                {
                    dbCart = new Cart
                    {
                        UserId = userId.Value,
                        CreatedDate = DateTime.Now
                    };

                    _context.Carts.Add(dbCart);
                    _context.SaveChanges();
                }

                var oldItems = _context.CartItems
                    .Where(x => x.CartId == dbCart.Id)
                    .ToList();

                _context.CartItems.RemoveRange(oldItems);

                foreach (var item in cart)
                {
                    _context.CartItems.Add(new CartItem
                    {
                        CartId = dbCart.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        SelectedColor = NormalizeVariantValue(item.SelectedColor),
                        SelectedWeight = NormalizeVariantValue(item.SelectedWeight),
                        SelectedDimension = NormalizeVariantValue(item.SelectedDimension)
                    });
                }

                _context.SaveChanges();
                HttpContext.Session.SetInt32("CartCount", cart.Count);
                return;
            }

            HttpContext.Session.SetObject(CartSessionKey, cart);
            HttpContext.Session.SetInt32("CartCount", cart.Count);
        }

        public IActionResult Index()
        {
            if (!CanUseCart())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var cart = GetCart();
            return View(cart);
        }

        public IActionResult Add(
            int id,
            int quantity = 1,
            string? selectedColor = null,
            string? selectedWeight = null,
            string? selectedDimension = null)
        {
            if (!CanUseCart())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var product = _context.Products.FirstOrDefault(x => x.Id == id && x.Status == "Active");

            if (product == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm.";
                return RedirectToAction("Index", "Product");
            }

            if (quantity <= 0)
            {
                quantity = 1;
            }

            var variants = GetActiveVariants(id);

            if (!ValidateSelectedOptions(
                    product,
                    variants,
                    ref selectedColor,
                    ref selectedWeight,
                    ref selectedDimension,
                    "thêm vào giỏ hàng"))
            {
                return RedirectToProductDetail(product);
            }

            var variant = FindProductVariant(id, selectedColor, selectedWeight, selectedDimension);

            if (variants.Any() && variant == null)
            {
                TempData["Error"] = "Phân loại sản phẩm không còn hợp lệ.";
                return RedirectToProductDetail(product);
            }

            var availableStock = variant != null ? variant.Stock : product.Stock;

            if (availableStock <= 0)
            {
                TempData["Error"] = $"Sản phẩm {GetVariantText(selectedColor, selectedWeight, selectedDimension)} hiện đã hết hàng.";
                return RedirectToProductDetail(product);
            }

            var cart = GetCart();

            var existingItem = cart.FirstOrDefault(x =>
                IsSameVariant(x, id, selectedColor, selectedWeight, selectedDimension));

            var totalSameVariantInCart = cart
                .Where(x => IsSameVariant(x, id, selectedColor, selectedWeight, selectedDimension))
                .Sum(x => x.Quantity);

            if (totalSameVariantInCart + quantity > availableStock)
            {
                TempData["Error"] = $"Sản phẩm {GetVariantText(selectedColor, selectedWeight, selectedDimension)} chỉ còn {availableStock} sản phẩm.";
                return RedirectToProductDetail(product);
            }

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItemViewModel
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = quantity,
                    ImageUrl = GetProductImageUrl(product, selectedColor),
                    SelectedColor = selectedColor,
                    SelectedWeight = selectedWeight,
                    SelectedDimension = selectedDimension
                });
            }

            SaveCart(cart);

            TempData["Success"] = "Đã thêm sản phẩm vào giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult BuyNow(
            int id,
            int quantity = 1,
            string? selectedColor = null,
            string? selectedWeight = null,
            string? selectedDimension = null)
        {
            if (!CanUseCart())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var product = _context.Products.FirstOrDefault(x => x.Id == id && x.Status == "Active");

            if (product == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm.";
                return RedirectToAction("Index", "Product");
            }

            if (quantity <= 0)
            {
                quantity = 1;
            }

            var variants = GetActiveVariants(id);

            if (!ValidateSelectedOptions(
                    product,
                    variants,
                    ref selectedColor,
                    ref selectedWeight,
                    ref selectedDimension,
                    "mua hàng"))
            {
                return RedirectToProductDetail(product);
            }

            var variant = FindProductVariant(id, selectedColor, selectedWeight, selectedDimension);

            if (variants.Any() && variant == null)
            {
                TempData["Error"] = "Phân loại sản phẩm không còn hợp lệ.";
                return RedirectToProductDetail(product);
            }

            var availableStock = variant != null ? variant.Stock : product.Stock;

            if (availableStock < quantity)
            {
                TempData["Error"] = $"Sản phẩm {GetVariantText(selectedColor, selectedWeight, selectedDimension)} chỉ còn {availableStock} sản phẩm.";
                return RedirectToProductDetail(product);
            }

            var cart = new List<CartItemViewModel>
            {
                new CartItemViewModel
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = quantity,
                    ImageUrl = GetProductImageUrl(product, selectedColor),
                    SelectedColor = selectedColor,
                    SelectedWeight = selectedWeight,
                    SelectedDimension = selectedDimension
                }
            };

            SaveCart(cart);

            return RedirectToAction("Checkout", "Order");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateQuantity(
            int productId,
            int quantity,
            string? selectedColor = null,
            string? selectedWeight = null,
            string? selectedDimension = null)
        {
            if (!CanUseCart())
            {
                return Json(new
                {
                    success = false,
                    message = "Bạn không có quyền thao tác giỏ hàng."
                });
            }

            if (quantity <= 0)
            {
                quantity = 1;
            }

            selectedColor = NormalizeVariantValue(selectedColor);
            selectedWeight = NormalizeVariantValue(selectedWeight);
            selectedDimension = NormalizeVariantValue(selectedDimension);

            var product = _context.Products.FirstOrDefault(x => x.Id == productId && x.Status == "Active");

            if (product == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Không tìm thấy sản phẩm."
                });
            }

            var variants = GetActiveVariants(productId);
            var variant = FindProductVariant(productId, selectedColor, selectedWeight, selectedDimension);

            if (variants.Any() && variant == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Phân loại sản phẩm không còn hợp lệ."
                });
            }

            var availableStock = variant != null ? variant.Stock : product.Stock;

            if (quantity > availableStock)
            {
                return Json(new
                {
                    success = false,
                    message = $"Sản phẩm này chỉ còn {availableStock} sản phẩm.",
                    maxStock = availableStock
                });
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId.HasValue)
            {
                var dbCart = _context.Carts
                    .FirstOrDefault(x => x.UserId == userId.Value);

                if (dbCart == null)
                {
                    return Json(new { success = false });
                }

                var dbItem = _context.CartItems.FirstOrDefault(x =>
                    x.CartId == dbCart.Id &&
                    x.ProductId == productId &&
                    x.SelectedColor == selectedColor &&
                    x.SelectedWeight == selectedWeight &&
                    x.SelectedDimension == selectedDimension);

                if (dbItem == null)
                {
                    return Json(new { success = false });
                }

                dbItem.Quantity = quantity;

                _context.SaveChanges();

                var cartCount = _context.CartItems.Count(x => x.CartId == dbCart.Id);
                HttpContext.Session.SetInt32("CartCount", cartCount);

                return Json(new { success = true });
            }

            var cart = GetCart();

            var item = cart.FirstOrDefault(x =>
                IsSameVariant(x, productId, selectedColor, selectedWeight, selectedDimension));

            if (item == null)
            {
                return Json(new { success = false });
            }

            item.Quantity = quantity;

            HttpContext.Session.SetObject(CartSessionKey, cart);
            HttpContext.Session.SetInt32("CartCount", cart.Count);

            return Json(new { success = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(
            int productId,
            string? selectedColor = null,
            string? selectedWeight = null,
            string? selectedDimension = null)
        {
            if (!CanUseCart())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            selectedColor = NormalizeVariantValue(selectedColor);
            selectedWeight = NormalizeVariantValue(selectedWeight);
            selectedDimension = NormalizeVariantValue(selectedDimension);

            var cart = GetCart();

            var item = cart.FirstOrDefault(x =>
                IsSameVariant(x, productId, selectedColor, selectedWeight, selectedDimension));

            if (item != null)
            {
                cart.Remove(item);
                SaveCart(cart);
                TempData["Success"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            }

            return RedirectToAction(nameof(Index));
        }

        public IActionResult Clear()
        {
            if (!CanUseCart())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId.HasValue)
            {
                var dbCart = _context.Carts.FirstOrDefault(x => x.UserId == userId.Value);

                if (dbCart != null)
                {
                    var items = _context.CartItems.Where(x => x.CartId == dbCart.Id).ToList();
                    _context.CartItems.RemoveRange(items);
                    _context.SaveChanges();
                }
            }
            else
            {
                HttpContext.Session.Remove(CartSessionKey);
            }

            HttpContext.Session.SetInt32("CartCount", 0);

            TempData["Success"] = "Đã xóa toàn bộ giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }
    }
}