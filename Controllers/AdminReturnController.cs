using KitaShop.Data;
using KitaShop.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KitaShop.Controllers
{
    public class AdminReturnController : Controller
    {
        private readonly KitaShopContext _context;

        public AdminReturnController(KitaShopContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? status)
        {
            var query = _context.ReturnRequests
                .Include(x => x.Order)
                .Include(x => x.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(x => x.Status == status);
            }

            var requests = await query
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            ViewBag.Status = status;

            return View(requests);
        }

        private decimal CalculateMaxRefundAmount(Order order)
        {
            var maxRefund = order.SubTotal - order.DiscountAmount;

            if (maxRefund < 0)
            {
                maxRefund = 0;
            }

            return maxRefund;
        }

        public async Task<IActionResult> Detail(int id)
        {
            var request = await _context.ReturnRequests
                .Include(x => x.Order)
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (request == null)
            {
                TempData["Error"] = "Không tìm thấy yêu cầu.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.MaxRefundAmount = request.Order != null
                ? CalculateMaxRefundAmount(request.Order)
                : 0;

            ViewBag.Products = await _context.Products
                .Where(x => x.Status == "Active")
                .OrderBy(x => x.Name)
                .ToListAsync();

            ViewBag.ProductVariants = await _context.ProductVariants
                .Where(x => x.IsActive)
                .OrderBy(x => x.ProductId)
                .ThenBy(x => x.ColorName)
                .ThenBy(x => x.WeightName)
                .ThenBy(x => x.DimensionName)
                .ToListAsync();

            return View(request);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id,
            string status,
            string? adminNote,
            string? refundStatus,
            decimal? refundAmount,
            string? refundMethod,
            string? refundTransactionCode,
            int? exchangeProductId,
            int? exchangeProductVariantId,
            int? exchangeQuantity,
            string? exchangeNote)
        {
            var request = await _context.ReturnRequests
                .Include(x => x.Order)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (request == null)
            {
                TempData["Error"] = "Không tìm thấy yêu cầu.";
                return RedirectToAction(nameof(Index));
            }

            var allowedStatuses = new[]
            {
                "Chờ xử lý",
                "Đã tiếp nhận",
                "Đã duyệt",
                "Từ chối",
                "Đã hoàn tất"
            };

            if (!allowedStatuses.Contains(status))
            {
                TempData["Error"] = "Trạng thái không hợp lệ.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            var isRefundRequest = request.RequestType == "Hoàn tiền";
            var isExchangeRequest = request.RequestType == "Đổi hàng";

            if (!isRefundRequest && !isExchangeRequest)
            {
                TempData["Error"] = "Loại yêu cầu không hợp lệ. Vui lòng dùng 'Đổi hàng' hoặc 'Hoàn tiền'.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            if (isRefundRequest && status == "Đã hoàn tất" && refundStatus != "Đã hoàn tiền")
            {
                TempData["Error"] = "Muốn hoàn tất yêu cầu hoàn tiền, vui lòng chọn trạng thái hoàn tiền là 'Đã hoàn tiền'.";
                return RedirectToAction(nameof(Detail), new { id });
            }

            if (isRefundRequest && refundStatus == "Đã hoàn tiền")
            {
                var maxRefundAmount = request.Order != null
                    ? CalculateMaxRefundAmount(request.Order)
                    : 0;

                if (refundAmount == null || refundAmount <= 0)
                {
                    TempData["Error"] = "Vui lòng nhập số tiền hoàn hợp lệ.";
                    return RedirectToAction(nameof(Detail), new { id });
                }

                if (refundAmount > maxRefundAmount)
                {
                    TempData["Error"] = $"Số tiền hoàn không được vượt quá {maxRefundAmount:N0}đ.";
                    return RedirectToAction(nameof(Detail), new { id });
                }
            }

            if (isExchangeRequest && status == "Đã hoàn tất")
            {
                if (!exchangeProductId.HasValue && !exchangeProductVariantId.HasValue)
                {
                    TempData["Error"] = "Vui lòng chọn sản phẩm đổi sang.";
                    return RedirectToAction(nameof(Detail), new { id });
                }

                if (exchangeQuantity == null || exchangeQuantity <= 0)
                {
                    TempData["Error"] = "Vui lòng nhập số lượng đổi hợp lệ.";
                    return RedirectToAction(nameof(Detail), new { id });
                }
            }

            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                request.Status = status;
                request.AdminNote = adminNote;
                request.UpdatedDate = DateTime.Now;

                if (isRefundRequest)
                {
                    request.RefundStatus = string.IsNullOrWhiteSpace(refundStatus)
                        ? request.RefundStatus
                        : refundStatus;

                    request.RefundAmount = refundAmount;
                    request.RefundMethod = refundMethod;
                    request.RefundTransactionCode = refundTransactionCode;

                    if (refundStatus == "Đã hoàn tiền")
                    {
                        request.RefundDate = DateTime.Now;
                        request.Status = "Đã hoàn tất";
                    }
                }

                if (isExchangeRequest)
                {
                    request.RefundStatus = "Không áp dụng";
                    request.RefundAmount = null;
                    request.RefundMethod = null;
                    request.RefundTransactionCode = null;
                    request.RefundDate = null;
                }

                if (request.Status == "Đã hoàn tất")
                {
                    if (isExchangeRequest)
                    {
                        ProcessExchangeForReturn(
                            request,
                            exchangeProductId,
                            exchangeProductVariantId,
                            exchangeQuantity,
                            exchangeNote
                        );
                    }
                    else if (isRefundRequest)
                    {
                        RestoreStockForReturn(request);

                        if (request.Order != null && request.RefundStatus == "Đã hoàn tiền")
                        {
                            request.Order.PaymentStatus = "Refunded";
                            request.Order.UpdatedDate = DateTime.Now;
                        }
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["Success"] = "Đã cập nhật trạng thái yêu cầu.";
                return RedirectToAction(nameof(Detail), new { id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                TempData["Error"] = $"Có lỗi khi cập nhật trạng thái yêu cầu: {ex.Message}";
                return RedirectToAction(nameof(Detail), new { id });
            }
        }

        private void ProcessExchangeForReturn(
            ReturnRequest returnRequest,
            int? exchangeProductId,
            int? exchangeProductVariantId,
            int? exchangeQuantity,
            string? exchangeNote)
        {
            if (returnRequest.IsExchangeStockProcessed)
            {
                return;
            }

            if (exchangeQuantity == null || exchangeQuantity <= 0)
            {
                throw new InvalidOperationException("Số lượng đổi không hợp lệ.");
            }

            Product? exchangeProduct = null;
            ProductVariant? exchangeVariant = null;

            if (exchangeProductVariantId.HasValue)
            {
                exchangeVariant = _context.ProductVariants
                    .FirstOrDefault(x => x.Id == exchangeProductVariantId.Value && x.IsActive);

                if (exchangeVariant == null)
                {
                    throw new InvalidOperationException("Biến thể sản phẩm đổi không hợp lệ.");
                }

                exchangeProduct = _context.Products
                    .FirstOrDefault(x => x.Id == exchangeVariant.ProductId && x.Status == "Active");
            }
            else if (exchangeProductId.HasValue)
            {
                exchangeProduct = _context.Products
                    .FirstOrDefault(x => x.Id == exchangeProductId.Value && x.Status == "Active");
            }

            if (exchangeProduct == null)
            {
                throw new InvalidOperationException("Sản phẩm đổi sang không hợp lệ.");
            }

            var exchangeProductHasVariants = _context.ProductVariants
                .Any(x => x.ProductId == exchangeProduct.Id && x.IsActive);

            if (exchangeProductHasVariants && exchangeVariant == null)
            {
                throw new InvalidOperationException("Sản phẩm đổi sang có phân loại. Vui lòng chọn màu/phân loại đổi sang.");
            }

            if (exchangeVariant != null)
            {
                if (exchangeVariant.Stock < exchangeQuantity.Value)
                {
                    throw new InvalidOperationException("Biến thể sản phẩm đổi sang không đủ tồn kho.");
                }
            }
            else
            {
                if (exchangeProduct.Stock < exchangeQuantity.Value)
                {
                    throw new InvalidOperationException("Sản phẩm đổi sang không đủ tồn kho.");
                }
            }

            RestoreStockForReturn(returnRequest);

            if (exchangeVariant != null)
            {
                exchangeVariant.Stock -= exchangeQuantity.Value;
                exchangeVariant.UpdatedDate = DateTime.Now;

                returnRequest.ExchangeProductId = exchangeProduct.Id;
                returnRequest.ExchangeProductVariantId = exchangeVariant.Id;
                returnRequest.ExchangeProductName = exchangeProduct.Name;
                returnRequest.ExchangeSelectedColor = exchangeVariant.ColorName;
                returnRequest.ExchangeSelectedWeight = exchangeVariant.WeightName;
                returnRequest.ExchangeSelectedDimension = exchangeVariant.DimensionName;
            }
            else
            {
                exchangeProduct.Stock -= exchangeQuantity.Value;
                exchangeProduct.UpdatedDate = DateTime.Now;

                returnRequest.ExchangeProductId = exchangeProduct.Id;
                returnRequest.ExchangeProductVariantId = null;
                returnRequest.ExchangeProductName = exchangeProduct.Name;
                returnRequest.ExchangeSelectedColor = null;
                returnRequest.ExchangeSelectedWeight = null;
                returnRequest.ExchangeSelectedDimension = null;
            }

            returnRequest.ExchangeQuantity = exchangeQuantity.Value;
            returnRequest.ExchangeNote = exchangeNote;

            var oldAmount = returnRequest.Order != null
                ? CalculateMaxRefundAmount(returnRequest.Order)
                : 0;

            var newAmount = exchangeProduct.Price * exchangeQuantity.Value;

            returnRequest.ExchangePriceDifference = newAmount - oldAmount;

            returnRequest.IsExchangeStockProcessed = true;
            returnRequest.ExchangeProcessedDate = DateTime.Now;
            returnRequest.UpdatedDate = DateTime.Now;

            SyncStockAfterReturn(new List<int> { exchangeProduct.Id });
        }

        private void RestoreStockForReturn(ReturnRequest returnRequest)
        {
            if (returnRequest.IsStockRestored)
            {
                return;
            }

            var details = _context.OrderDetails
                .Where(x => x.OrderId == returnRequest.OrderId)
                .ToList();

            if (!details.Any())
            {
                return;
            }

            foreach (var item in details)
            {
                ProductVariant? variant = null;

                if (item.ProductVariantId.HasValue)
                {
                    variant = _context.ProductVariants
                        .FirstOrDefault(x => x.Id == item.ProductVariantId.Value);
                }

                if (variant == null)
                {
                    var selectedColor = (item.SelectedColor ?? "").Trim();
                    var selectedWeight = (item.SelectedWeight ?? "").Trim();
                    var selectedDimension = (item.SelectedDimension ?? "").Trim();

                    variant = _context.ProductVariants.FirstOrDefault(x =>
                        x.ProductId == item.ProductId &&
                        x.IsActive &&
                        (x.ColorName ?? "").Trim() == selectedColor &&
                        (x.WeightName ?? "").Trim() == selectedWeight &&
                        (x.DimensionName ?? "").Trim() == selectedDimension);
                }

                if (variant != null)
                {
                    variant.Stock += item.Quantity;
                    variant.UpdatedDate = DateTime.Now;
                }
                else
                {
                    var product = _context.Products.FirstOrDefault(x => x.Id == item.ProductId);

                    if (product != null)
                    {
                        product.Stock += item.Quantity;
                        product.UpdatedDate = DateTime.Now;
                    }
                }
            }

            SyncStockAfterReturn(details.Select(x => x.ProductId).Distinct().ToList());

            returnRequest.IsStockRestored = true;
            returnRequest.StockRestoredDate = DateTime.Now;
            returnRequest.UpdatedDate = DateTime.Now;
        }

        private void SyncStockAfterReturn(List<int> productIds)
        {
            foreach (var productId in productIds.Distinct())
            {
                var activeVariants = _context.ProductVariants
                    .Where(x => x.ProductId == productId && x.IsActive)
                    .ToList();

                var product = _context.Products.FirstOrDefault(x => x.Id == productId);

                if (product != null)
                {
                    if (activeVariants.Any())
                    {
                        product.Stock = activeVariants.Sum(x => x.Stock);
                    }

                    product.UpdatedDate = DateTime.Now;
                }

                var colors = _context.ProductColors
                    .Where(x => x.ProductId == productId)
                    .ToList();

                foreach (var color in colors)
                {
                    var colorName = (color.ColorName ?? "").Trim();

                    var colorVariants = activeVariants
                        .Where(x => (x.ColorName ?? "").Trim() == colorName)
                        .ToList();

                    if (colorVariants.Any())
                    {
                        color.ColorStock = colorVariants.Sum(x => x.Stock);
                    }
                }
            }
        }
    }
}
