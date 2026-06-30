using KitaShop.Data;
using KitaShop.Extensions;
using KitaShop.Models;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace KitaShop.Controllers
{
    public class OrderController : Controller
    {
        private readonly KitaShopContext _context;

        private const string CartSessionKey = "Cart";
        private const string CheckoutSelectionSessionKey = "CheckoutSelection";

        public OrderController(KitaShopContext context)
        {
            _context = context;
        }

        private bool IsAdminOrStaff()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin" || role == "Staff";
        }

        private bool IsLoggedInUser()
        {
            return HttpContext.Session.GetInt32("UserId") != null;
        }

        private static string NormalizeOption(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? "" : value.Trim();
        }

        private ProductVariant? FindProductVariant(
            int productId,
            string? selectedColor,
            string? selectedWeight,
            string? selectedDimension)
        {
            var color = NormalizeOption(selectedColor);
            var weight = NormalizeOption(selectedWeight);
            var dimension = NormalizeOption(selectedDimension);

            return _context.ProductVariants.FirstOrDefault(x =>
                x.ProductId == productId &&
                x.IsActive &&
                (x.ColorName ?? "").Trim() == color &&
                (x.WeightName ?? "").Trim() == weight &&
                (x.DimensionName ?? "").Trim() == dimension);
        }

        private string BuildVariantName(string? color, string? weight, string? dimension)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(color))
            {
                parts.Add($"Màu: {color.Trim()}");
            }

            if (!string.IsNullOrWhiteSpace(weight))
            {
                parts.Add($"Khối lượng: {weight.Trim()}");
            }

            if (!string.IsNullOrWhiteSpace(dimension))
            {
                parts.Add($"Kích thước: {dimension.Trim()}");
            }

            return parts.Any() ? string.Join(", ", parts) : "Mặc định";
        }

        private void SyncStockForProducts(IEnumerable<int> productIds)
        {
            var ids = productIds.Distinct().ToList();

            foreach (var productId in ids)
            {
                var product = _context.Products.FirstOrDefault(x => x.Id == productId);

                if (product != null)
                {
                    product.Stock = _context.ProductVariants
                        .Where(x => x.ProductId == productId && x.IsActive)
                        .Sum(x => (int?)x.Stock) ?? 0;

                    product.UpdatedDate = DateTime.Now;
                }

                var colors = _context.ProductColors
                    .Where(x => x.ProductId == productId)
                    .ToList();

                foreach (var color in colors)
                {
                    var colorName = NormalizeOption(color.ColorName);

                    color.ColorStock = _context.ProductVariants
                        .Where(x => x.ProductId == productId &&
                                    x.IsActive &&
                                    (x.ColorName ?? "").Trim() == colorName)
                        .Sum(x => (int?)x.Stock) ?? 0;
                }
            }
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
                    return new List<CartItemViewModel>();
                }

                return _context.CartItems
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
            }

            return HttpContext.Session.GetObject<List<CartItemViewModel>>(CartSessionKey)
                   ?? new List<CartItemViewModel>();
        }

        private string BuildCartItemKey(CartItemViewModel item)
        {
            return $"{item.ProductId}|{NormalizeOption(item.SelectedColor)}|{NormalizeOption(item.SelectedWeight)}|{NormalizeOption(item.SelectedDimension)}";
        }

        private List<string> GetCheckoutSelection()
        {
            var json = HttpContext.Session.GetString(CheckoutSelectionSessionKey);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<string>();
            }

            return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
        }

        private void SaveCheckoutSelection(List<string> selectedKeys)
        {
            HttpContext.Session.SetString(
                CheckoutSelectionSessionKey,
                JsonSerializer.Serialize(selectedKeys)
            );
        }

        private void ClearCheckoutSelection()
        {
            HttpContext.Session.Remove(CheckoutSelectionSessionKey);
        }

        private List<CartItemViewModel> GetCheckoutItemsFromSelection()
        {
            var cart = GetCart();
            var selectedKeys = GetCheckoutSelection();

            if (!selectedKeys.Any())
            {
                return cart;
            }

            var selectedSet = selectedKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);

            return cart
                .Where(x => selectedSet.Contains(BuildCartItemKey(x)))
                .ToList();
        }

        private void SaveCart(List<CartItemViewModel> cart)
        {
            HttpContext.Session.SetObject(CartSessionKey, cart);
            HttpContext.Session.SetInt32("CartCount", cart.Sum(x => x.Quantity));
        }

        private void RemovePurchasedItemsFromCart(List<CartItemViewModel> purchasedItems)
        {
            if (purchasedItems == null || !purchasedItems.Any())
            {
                return;
            }

            var purchasedKeySet = purchasedItems
                .Select(BuildCartItemKey)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId.HasValue)
            {
                var dbCart = _context.Carts
                    .Include(c => c.CartItems)
                    .FirstOrDefault(c => c.UserId == userId.Value);

                if (dbCart == null)
                {
                    HttpContext.Session.SetInt32("CartCount", 0);
                    HttpContext.Session.Remove(CartSessionKey);
                    return;
                }

                var itemsToRemove = dbCart.CartItems
                    .Where(x =>
                    {
                        var key = $"{x.ProductId}|{NormalizeOption(x.SelectedColor)}|{NormalizeOption(x.SelectedWeight)}|{NormalizeOption(x.SelectedDimension)}";
                        return purchasedKeySet.Contains(key);
                    })
                    .ToList();

                if (itemsToRemove.Any())
                {
                    _context.CartItems.RemoveRange(itemsToRemove);
                    _context.SaveChanges();
                }

                var remainingCount = _context.CartItems
                    .Where(x => x.CartId == dbCart.Id)
                    .Sum(x => (int?)x.Quantity) ?? 0;

                HttpContext.Session.SetInt32("CartCount", remainingCount);
                HttpContext.Session.Remove(CartSessionKey);

                return;
            }

            var cart = HttpContext.Session.GetObject<List<CartItemViewModel>>(CartSessionKey)
                       ?? new List<CartItemViewModel>();

            var remainingCart = cart
                .Where(x => !purchasedKeySet.Contains(BuildCartItemKey(x)))
                .ToList();

            SaveCart(remainingCart);
        }

        private void LoadAvailableVouchers()
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            var now = DateTime.Now;

            var publicVouchers = _context.Vouchers
                .Where(x => !x.RequireSaveToUse
                         && x.IsActive
                         && x.UsedCount < x.Quantity
                         && (x.ExpiryDate == null || x.ExpiryDate >= now))
                .ToList();

            var savedVouchers = new List<Voucher>();

            if (userId != null)
            {
                savedVouchers = _context.UserVouchers
                    .Where(x => x.UserId == userId.Value && !x.IsUsed)
                    .Join(_context.Vouchers,
                        uv => uv.VoucherId,
                        v => v.Id,
                        (uv, v) => v)
                    .Where(x => x.IsActive
                             && x.UsedCount < x.Quantity
                             && (x.ExpiryDate == null || x.ExpiryDate >= now))
                    .ToList();
            }

            var availableVouchers = publicVouchers
                .Concat(savedVouchers)
                .GroupBy(x => x.Id)
                .Select(g => g.First())
                .OrderBy(x => x.ExpiryDate)
                .ThenBy(x => x.Code)
                .ToList();

            ViewBag.AvailableVouchers = availableVouchers;
        }

        private decimal GetShippingFeeByProvince(string? provinceName)
        {
            if (string.IsNullOrWhiteSpace(provinceName))
            {
                return 30000m;
            }

            provinceName = provinceName.Trim();

            return provinceName switch
            {
                "Hà Nội" => 20000m,
                "Hồ Chí Minh" => 25000m,
                "TP. Hồ Chí Minh" => 25000m,
                "Đà Nẵng" => 25000m,
                "Hải Phòng" => 25000m,
                "Cần Thơ" => 30000m,
                "Bình Dương" => 30000m,
                "Đồng Nai" => 30000m,
                _ => 35000m
            };
        }

        private Voucher? GetUsableVoucher(string? code, decimal subTotal, out string errorMessage)
        {
            errorMessage = "";

            if (string.IsNullOrWhiteSpace(code))
            {
                errorMessage = "Vui lòng nhập mã giảm giá.";
                return null;
            }

            code = code.Trim().ToUpper();

            var voucher = _context.Vouchers.FirstOrDefault(x =>
                x.Code == code &&
                x.IsActive &&
                x.UsedCount < x.Quantity &&
                (x.ExpiryDate == null || x.ExpiryDate >= DateTime.Now));

            if (voucher == null)
            {
                errorMessage = "Mã không hợp lệ, đã hết lượt hoặc đã hết hạn.";
                return null;
            }

            if (subTotal < voucher.MinOrderValue)
            {
                errorMessage = $"Đơn tối thiểu {voucher.MinOrderValue:N0}₫ mới dùng được mã này.";
                return null;
            }

            if (!voucher.RequireSaveToUse)
            {
                return voucher;
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
            {
                errorMessage = "Mã này cần được lưu vào tài khoản trước khi sử dụng. Vui lòng đăng nhập để lưu mã.";
                return null;
            }

            bool hasSavedVoucher = _context.UserVouchers.Any(x =>
                x.UserId == userId.Value &&
                x.VoucherId == voucher.Id &&
                !x.IsUsed);

            if (!hasSavedVoucher)
            {
                errorMessage = "Mã này là mã cá nhân/cần lưu. Vui lòng lưu mã trước khi sử dụng.";
                return null;
            }

            return voucher;
        }

        private CheckoutViewModel BuildCheckoutViewModel(List<CartItemViewModel> cart, string? voucherCode, string? provinceName)
        {
            var vm = new CheckoutViewModel
            {
                Items = cart,
                SelectedProvinceName = provinceName
            };

            decimal subTotal = cart.Sum(x => x.Price * x.Quantity);
            decimal discountAmount = 0;
            decimal shippingDiscountAmount = 0;

            decimal shippingFee = GetShippingFeeByProvince(provinceName);

            var setting = _context.Settings.OrderByDescending(x => x.Id).FirstOrDefault();

            if (setting != null && subTotal >= setting.FreeShipFrom)
            {
                shippingFee = 0;
            }

            if (!string.IsNullOrWhiteSpace(voucherCode))
            {
                var voucher = GetUsableVoucher(voucherCode, subTotal, out string voucherError);

                if (voucher == null)
                {
                    ModelState.AddModelError("VoucherCode", voucherError);
                }
                else
                {
                    if (voucher.DiscountType == "Percent")
                    {
                        discountAmount = subTotal * voucher.DiscountValue / 100m;

                        if (voucher.MaxDiscount.HasValue && discountAmount > voucher.MaxDiscount.Value)
                        {
                            discountAmount = voucher.MaxDiscount.Value;
                        }
                    }
                    else if (voucher.DiscountType == "Fixed")
                    {
                        discountAmount = voucher.DiscountValue;
                    }
                    else if (voucher.DiscountType == "Ship")
                    {
                        shippingDiscountAmount = voucher.DiscountValue;

                        if (voucher.MaxDiscount.HasValue && shippingDiscountAmount > voucher.MaxDiscount.Value)
                        {
                            shippingDiscountAmount = voucher.MaxDiscount.Value;
                        }

                        if (shippingDiscountAmount > shippingFee)
                        {
                            shippingDiscountAmount = shippingFee;
                        }
                    }
                }
            }

            if (discountAmount > subTotal)
            {
                discountAmount = subTotal;
            }

            var finalShippingFee = shippingFee - shippingDiscountAmount;

            if (finalShippingFee < 0)
            {
                finalShippingFee = 0;
            }

            var totalMoney = subTotal - discountAmount + finalShippingFee;

            if (totalMoney < 0)
            {
                totalMoney = 0;
            }

            vm.SubTotal = subTotal;
            vm.DiscountAmount = discountAmount;
            vm.ShippingFee = shippingFee;
            vm.ShippingDiscountAmount = shippingDiscountAmount;
            vm.TotalMoney = totalMoney;
            vm.ShippingFeeOverride = shippingFee;

            return vm;
        }

        private void RebindCheckoutViewModel(CheckoutViewModel model, CheckoutViewModel checkoutVm)
        {
            model.Items = checkoutVm.Items;
            model.SubTotal = checkoutVm.SubTotal;
            model.DiscountAmount = checkoutVm.DiscountAmount;
            model.ShippingFee = checkoutVm.ShippingFee;
            model.ShippingDiscountAmount = checkoutVm.ShippingDiscountAmount;
            model.TotalMoney = checkoutVm.TotalMoney;
            model.ShippingFeeOverride = checkoutVm.ShippingFee;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CheckoutSelected(List<string> selectedKeys)
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var cart = GetCart();

            if (!cart.Any())
            {
                TempData["Error"] = "Giỏ hàng đang trống.";
                return RedirectToAction("Index", "Cart");
            }

            if (selectedKeys == null || !selectedKeys.Any())
            {
                TempData["Error"] = "Vui lòng chọn ít nhất một sản phẩm để thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            var selectedSet = selectedKeys.ToHashSet(StringComparer.OrdinalIgnoreCase);

            var selectedItems = cart
                .Where(x => selectedSet.Contains(BuildCartItemKey(x)))
                .ToList();

            if (!selectedItems.Any())
            {
                TempData["Error"] = "Không tìm thấy sản phẩm đã chọn trong giỏ hàng.";
                return RedirectToAction("Index", "Cart");
            }

            SaveCheckoutSelection(selectedItems.Select(BuildCartItemKey).ToList());

            return RedirectToAction(nameof(Checkout));
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var cart = GetCheckoutItemsFromSelection();

            if (!cart.Any())
            {
                ClearCheckoutSelection();
                TempData["Error"] = "Không có sản phẩm nào để thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            var vm = BuildCheckoutViewModel(cart, null, null);

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId != null)
            {
                var user = _context.Users.FirstOrDefault(x => x.Id == userId && !x.IsDeleted);

                if (user != null)
                {
                    vm.FullName = user.FullName;
                    vm.Phone = user.Phone;
                    vm.ProvinceCode = user.ProvinceCode;
                    vm.DistrictCode = user.DistrictCode;
                    vm.WardCode = user.WardCode;
                    vm.AddressDetail = user.AddressDetail;
                    vm.Address = user.Address;
                }
            }

            LoadAvailableVouchers();

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Checkout(CheckoutViewModel model)
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var cart = GetCheckoutItemsFromSelection();

            if (!cart.Any())
            {
                ClearCheckoutSelection();
                TempData["Error"] = "Không có sản phẩm nào để thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            var checkoutVm = BuildCheckoutViewModel(cart, model.VoucherCode, model.SelectedProvinceName);

            if (string.IsNullOrWhiteSpace(model.FullName))
            {
                ModelState.AddModelError("FullName", "Vui lòng nhập họ tên người nhận.");
            }

            if (string.IsNullOrWhiteSpace(model.Phone))
            {
                ModelState.AddModelError("Phone", "Vui lòng nhập số điện thoại người nhận.");
            }

            if (string.IsNullOrWhiteSpace(model.SelectedProvinceName) || string.IsNullOrWhiteSpace(model.Address))
            {
                ModelState.AddModelError("Address", "Vui lòng chọn đầy đủ địa chỉ nhận hàng.");
            }

            if (!ModelState.IsValid)
            {
                RebindCheckoutViewModel(model, checkoutVm);
                LoadAvailableVouchers();
                return View(model);
            }

            var validPaymentMethods = new[] { "COD", "Banking" };

            if (!validPaymentMethods.Contains(model.PaymentMethod))
            {
                ModelState.AddModelError("PaymentMethod", "Phương thức thanh toán không hợp lệ.");
                RebindCheckoutViewModel(model, checkoutVm);
                LoadAvailableVouchers();
                return View(model);
            }

            var groupedByProduct = cart
                .GroupBy(x => x.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    ProductName = g.First().ProductName
                })
                .ToList();

            var groupedByVariant = cart
                .GroupBy(x => new
                {
                    x.ProductId,
                    ColorName = NormalizeOption(x.SelectedColor),
                    WeightName = NormalizeOption(x.SelectedWeight),
                    DimensionName = NormalizeOption(x.SelectedDimension)
                })
                .Select(g => new
                {
                    g.Key.ProductId,
                    g.Key.ColorName,
                    g.Key.WeightName,
                    g.Key.DimensionName,
                    ProductName = g.First().ProductName,
                    TotalQuantity = g.Sum(x => x.Quantity)
                })
                .ToList();

            foreach (var group in groupedByProduct)
            {
                var product = _context.Products.FirstOrDefault(x => x.Id == group.ProductId && x.Status == "Active");

                if (product == null)
                {
                    ModelState.AddModelError("", $"Sản phẩm '{group.ProductName}' không còn tồn tại hoặc đã ngừng bán.");
                    RebindCheckoutViewModel(model, checkoutVm);
                    LoadAvailableVouchers();
                    return View(model);
                }
            }

            foreach (var group in groupedByVariant)
            {
                var variant = FindProductVariant(
                    group.ProductId,
                    group.ColorName,
                    group.WeightName,
                    group.DimensionName);

                if (variant == null)
                {
                    var variantName = BuildVariantName(group.ColorName, group.WeightName, group.DimensionName);
                    ModelState.AddModelError("", $"Biến thể '{variantName}' của sản phẩm '{group.ProductName}' không còn hợp lệ.");
                    RebindCheckoutViewModel(model, checkoutVm);
                    LoadAvailableVouchers();
                    return View(model);
                }

                if (variant.Stock <= 0)
                {
                    var variantName = BuildVariantName(group.ColorName, group.WeightName, group.DimensionName);
                    ModelState.AddModelError("", $"Biến thể '{variantName}' của sản phẩm '{group.ProductName}' hiện đã hết hàng.");
                    RebindCheckoutViewModel(model, checkoutVm);
                    LoadAvailableVouchers();
                    return View(model);
                }

                if (group.TotalQuantity > variant.Stock)
                {
                    var variantName = BuildVariantName(group.ColorName, group.WeightName, group.DimensionName);
                    ModelState.AddModelError("", $"Biến thể '{variantName}' của sản phẩm '{group.ProductName}' chỉ còn {variant.Stock}, nhưng giỏ hàng đang đặt {group.TotalQuantity}.");
                    RebindCheckoutViewModel(model, checkoutVm);
                    LoadAvailableVouchers();
                    return View(model);
                }
            }

            using var transaction = _context.Database.BeginTransaction();

            try
            {
                int? userId = HttpContext.Session.GetInt32("UserId");

                var finalShippingFee = checkoutVm.ShippingFee - checkoutVm.ShippingDiscountAmount;

                if (finalShippingFee < 0)
                {
                    finalShippingFee = 0;
                }

                var order = new Order
                {
                    UserId = userId,
                    FullName = model.FullName.Trim(),
                    Phone = model.Phone.Trim(),
                    Address = model.Address.Trim(),
                    SubTotal = checkoutVm.SubTotal,
                    DiscountAmount = checkoutVm.DiscountAmount,
                    ShippingFee = finalShippingFee,
                    TotalMoney = checkoutVm.TotalMoney,
                    OrderStatus = "Pending",
                    PaymentStatus = "Unpaid",
                    PaymentMethod = model.PaymentMethod,
                    TrackingNumber = "",
                    Note = string.IsNullOrWhiteSpace(model.Note) ? "" : model.Note.Trim(),
                    VoucherCode = string.IsNullOrWhiteSpace(model.VoucherCode) ? null : model.VoucherCode.Trim().ToUpper(),
                    OrderDate = DateTime.Now
                };

                _context.Orders.Add(order);
                _context.SaveChanges();

                foreach (var item in cart)
                {
                    var product = _context.Products.First(x => x.Id == item.ProductId);

                    var variant = FindProductVariant(
                        item.ProductId,
                        item.SelectedColor,
                        item.SelectedWeight,
                        item.SelectedDimension);

                    _context.OrderDetails.Add(new OrderDetail
                    {
                        OrderId = order.Id,
                        ProductId = product.Id,
                        ProductVariantId = variant?.Id,
                        ProductName = product.Name,
                        ProductImage = product.Image,
                        Price = product.Price,
                        Quantity = item.Quantity,
                        SelectedColor = item.SelectedColor,
                        SelectedWeight = item.SelectedWeight,
                        SelectedDimension = item.SelectedDimension
                    });
                }

                foreach (var group in groupedByVariant)
                {
                    var variant = FindProductVariant(
                        group.ProductId,
                        group.ColorName,
                        group.WeightName,
                        group.DimensionName);

                    if (variant == null || variant.Stock < group.TotalQuantity)
                    {
                        throw new InvalidOperationException("Tồn kho biến thể không hợp lệ khi tạo đơn.");
                    }

                    variant.Stock -= group.TotalQuantity;
                    variant.UpdatedDate = DateTime.Now;
                }

                SyncStockForProducts(groupedByVariant.Select(x => x.ProductId));

                if (!string.IsNullOrWhiteSpace(order.VoucherCode))
                {
                    var voucher = _context.Vouchers.FirstOrDefault(x => x.Code == order.VoucherCode);

                    if (voucher != null)
                    {
                        voucher.UsedCount += 1;

                        int? currentUserId = HttpContext.Session.GetInt32("UserId");

                        if (currentUserId != null)
                        {
                            var userVoucher = _context.UserVouchers
                                .FirstOrDefault(x => x.UserId == currentUserId.Value
                                                  && x.VoucherId == voucher.Id
                                                  && !x.IsUsed);

                            if (userVoucher != null)
                            {
                                userVoucher.IsUsed = true;
                            }
                        }
                    }
                }

                _context.SaveChanges();
                transaction.Commit();

                RemovePurchasedItemsFromCart(cart);
                ClearCheckoutSelection();

                TempData["Success"] = "Đặt hàng thành công.";
                return RedirectToAction(nameof(OrderSuccess), new { id = order.Id });
            }
            catch
            {
                transaction.Rollback();

                ModelState.AddModelError("", "Có lỗi xảy ra khi tạo đơn hàng.");

                RebindCheckoutViewModel(model, checkoutVm);
                LoadAvailableVouchers();

                return View(model);
            }
        }

        public IActionResult OrderSuccess(int id)
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var order = userId != null
                ? _context.Orders.FirstOrDefault(x => x.Id == id && x.UserId == userId)
                : _context.Orders.FirstOrDefault(x => x.Id == id && x.UserId == null);

            if (order == null)
            {
                return NotFound();
            }

            ViewBag.OrderDetails = _context.OrderDetails
                .Where(x => x.OrderId == id)
                .ToList();

            return View(order);
        }

        // =========================================================
        // TRA CỨU ĐƠN HÀNG CHO KHÁCH CHƯA ĐĂNG NHẬP
        // =========================================================
        [HttpGet]
        public IActionResult Track()
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            return View(new OrderLookupViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Track(OrderLookupViewModel model)
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            model.OrderCode = model.OrderCode?.Trim() ?? "";
            model.Phone = NormalizePhone(model.Phone);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string orderCode = model.OrderCode
                .Replace("#", "")
                .Trim()
                .ToUpper();

            string phone = NormalizePhone(model.Phone);

            List<Order> candidateOrders;

            if (int.TryParse(orderCode, out int orderId))
            {
                candidateOrders = _context.Orders
                    .Where(x => x.Id == orderId)
                    .ToList();
            }
            else
            {
                candidateOrders = _context.Orders
                    .Where(x => x.TrackingNumber != null
                             && x.TrackingNumber.ToUpper() == orderCode
                             && x.TrackingNumber.ToUpper() != "CHUA_CO")
                    .ToList();
            }

            var order = candidateOrders
                .FirstOrDefault(x => NormalizePhone(x.Phone) == phone);

            if (order == null)
            {
                ModelState.AddModelError("", "Không tìm thấy đơn hàng. Vui lòng kiểm tra lại mã đơn và số điện thoại.");
                return View(model);
            }

            model.Order = order;
            model.OrderDetails = _context.OrderDetails
                .Where(x => x.OrderId == order.Id)
                .ToList();

            return View(model);
        }

        private static string NormalizePhone(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
            {
                return "";
            }

            return new string(phone.Where(char.IsDigit).ToArray());
        }

        public IActionResult MyOrders()
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem đơn hàng.";
                return RedirectToAction("Login", "Account");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var orders = _context.Orders
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.OrderDate)
                .ToList();

            return View(orders);
        }

        public IActionResult Detail(int id)
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để xem đơn hàng.";
                return RedirectToAction("Login", "Account");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var order = _context.Orders.FirstOrDefault(x => x.Id == id && x.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            ViewBag.OrderDetails = _context.OrderDetails
                .Where(x => x.OrderId == id)
                .ToList();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancel(int id, string cancelReason, string? cancelNote)
        {
            if (IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            if (!IsLoggedInUser())
            {
                TempData["Error"] = "Vui lòng đăng nhập để thao tác đơn hàng.";
                return RedirectToAction("Login", "Account");
            }

            int? userId = HttpContext.Session.GetInt32("UserId");

            var order = _context.Orders.FirstOrDefault(x => x.Id == id && x.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            if (order.OrderStatus != "Pending")
            {
                TempData["Error"] = "Chỉ được hủy đơn hàng đang chờ xử lý.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            if (string.IsNullOrWhiteSpace(cancelReason))
            {
                TempData["Error"] = "Vui lòng chọn lý do hủy đơn.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            using var transaction = _context.Database.BeginTransaction();

            try
            {
                var details = _context.OrderDetails
                    .Where(x => x.OrderId == id)
                    .ToList();

                var groupedByVariant = details
                    .GroupBy(x => new
                    {
                        x.ProductVariantId,
                        x.ProductId,
                        ColorName = NormalizeOption(x.SelectedColor),
                        WeightName = NormalizeOption(x.SelectedWeight),
                        DimensionName = NormalizeOption(x.SelectedDimension)
                    })
                    .Select(g => new
                    {
                        g.Key.ProductVariantId,
                        g.Key.ProductId,
                        g.Key.ColorName,
                        g.Key.WeightName,
                        g.Key.DimensionName,
                        TotalQuantity = g.Sum(x => x.Quantity)
                    })
                    .ToList();

                foreach (var group in groupedByVariant)
                {
                    ProductVariant? variant = null;

                    if (group.ProductVariantId.HasValue)
                    {
                        variant = _context.ProductVariants.FirstOrDefault(x => x.Id == group.ProductVariantId.Value);
                    }

                    variant ??= FindProductVariant(
                        group.ProductId,
                        group.ColorName,
                        group.WeightName,
                        group.DimensionName);

                    if (variant != null)
                    {
                        variant.Stock += group.TotalQuantity;
                        variant.UpdatedDate = DateTime.Now;
                    }
                }

                SyncStockForProducts(groupedByVariant.Select(x => x.ProductId));

                order.OrderStatus = "Cancelled";
                order.CancelledBy = "Customer";
                order.CancelReason = cancelReason.Trim();
                order.CancelNote = string.IsNullOrWhiteSpace(cancelNote) ? null : cancelNote.Trim();
                order.CancelledDate = DateTime.Now;
                order.UpdatedDate = DateTime.Now;

                _context.SaveChanges();
                transaction.Commit();

                TempData["Success"] = "Hủy đơn hàng thành công.";
            }
            catch
            {
                transaction.Rollback();
                TempData["Error"] = "Có lỗi khi hủy đơn hàng.";
            }

            return RedirectToAction(nameof(Detail), new { id });
        }

        [HttpPost]
        public IActionResult ApplyVoucher([FromBody] ApplyVoucherRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Code))
            {
                return Json(new
                {
                    success = false,
                    message = "Vui lòng nhập mã giảm giá."
                });
            }

            var voucher = GetUsableVoucher(request.Code, request.SubTotal, out string voucherError);

            if (voucher == null)
            {
                return Json(new
                {
                    success = false,
                    message = voucherError
                });
            }

            decimal discount = 0;
            decimal shippingDiscount = 0;

            if (voucher.DiscountType == "Percent")
            {
                discount = request.SubTotal * voucher.DiscountValue / 100m;

                if (voucher.MaxDiscount.HasValue && discount > voucher.MaxDiscount.Value)
                {
                    discount = voucher.MaxDiscount.Value;
                }
            }
            else if (voucher.DiscountType == "Fixed")
            {
                discount = voucher.DiscountValue;
            }
            else if (voucher.DiscountType == "Ship")
            {
                shippingDiscount = voucher.DiscountValue;

                if (voucher.MaxDiscount.HasValue && shippingDiscount > voucher.MaxDiscount.Value)
                {
                    shippingDiscount = voucher.MaxDiscount.Value;
                }

                if (shippingDiscount > request.ShippingFee)
                {
                    shippingDiscount = request.ShippingFee;
                }
            }

            if (discount > request.SubTotal)
            {
                discount = request.SubTotal;
            }

            var finalShippingFee = request.ShippingFee - shippingDiscount;

            if (finalShippingFee < 0)
            {
                finalShippingFee = 0;
            }

            var total = request.SubTotal - discount + finalShippingFee;

            if (total < 0)
            {
                total = 0;
            }

            return Json(new
            {
                success = true,
                message = "Áp dụng mã thành công.",
                discount,
                shippingDiscount,
                shippingFee = request.ShippingFee,
                finalShippingFee,
                total
            });
        }
    }
}
