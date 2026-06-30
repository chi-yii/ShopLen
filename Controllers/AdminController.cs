using KitaShop.Data;
using KitaShop.Models;
using KitaShop.Services;
using KitaShop.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel;

namespace KitaShop.Controllers
{
    public class AdminController : Controller
    {
        private readonly KitaShopContext _context;
        private readonly IActivityLogService _activityLogService;

        public AdminController(
            KitaShopContext context,
            IActivityLogService activityLogService)
        {
            _context = context;
            _activityLogService = activityLogService;
        }

        private bool IsAdminOrStaff()
        {
            var role = HttpContext.Session.GetString("Role");
            return role == "Admin" || role == "Staff";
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

        private List<ReturnRequest> GetCompletedReturnsForOrders(List<int> orderIds)
        {
            if (orderIds == null || !orderIds.Any())
            {
                return new List<ReturnRequest>();
            }

            return _context.ReturnRequests
                .Include(x => x.Order)
                .Where(x =>
                    orderIds.Contains(x.OrderId) &&
                    x.Status == "Đã hoàn tất" &&
                    x.RefundStatus == "Đã hoàn tiền")
                .ToList();
        }

        private decimal CalculateReturnDeductionForOrder(Order order, List<ReturnRequest> returnList)
        {
            var returnsOfOrder = returnList
                .Where(x => x.OrderId == order.Id)
                .ToList();

            if (!returnsOfOrder.Any())
            {
                return 0;
            }

            var maxRefund = CalculateMaxRefundAmount(order);

            decimal deduction = 0;

            foreach (var item in returnsOfOrder)
            {
                if (item.RefundAmount.HasValue && item.RefundAmount.Value > 0)
                {
                    deduction += item.RefundAmount.Value;
                }
                else
                {
                    deduction += maxRefund;
                }
            }

            if (deduction > maxRefund)
            {
                deduction = maxRefund;
            }

            if (deduction < 0)
            {
                deduction = 0;
            }

            return deduction;
        }

        private decimal GetNetRevenue(IQueryable<Order> orderQuery)
        {
            var orderList = orderQuery.ToList();

            if (!orderList.Any())
            {
                return 0;
            }

            var grossRevenue = orderList.Sum(x => x.TotalMoney);

            var orderIds = orderList.Select(x => x.Id).ToList();

            var returnList = GetCompletedReturnsForOrders(orderIds);

            var totalDeduction = orderList.Sum(order =>
                CalculateReturnDeductionForOrder(order, returnList)
            );

            var netRevenue = grossRevenue - totalDeduction;

            return netRevenue < 0 ? 0 : netRevenue;
        }

        public IActionResult Index(DateTime? fromDate, DateTime? toDate)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            var now = DateTime.Now;
            var monthStart = new DateTime(now.Year, now.Month, 1);
            var nextMonthStart = monthStart.AddMonths(1);

            var ordersQuery = _context.Orders.AsQueryable();

            if (fromDate.HasValue)
            {
                ordersQuery = ordersQuery.Where(x => x.OrderDate >= fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);
                ordersQuery = ordersQuery.Where(x => x.OrderDate < endDate);
            }

            var completedOrders = ordersQuery
                .Where(x => x.OrderStatus == "Completed");

            var chartMonths = Enumerable.Range(0, 6)
                .Select(i => monthStart.AddMonths(-(5 - i)))
                .ToList();

            var revenueChart = chartMonths
                .Select(start => new
                {
                    Label = $"T{start.Month}",
                    Revenue = GetNetRevenue(
                        completedOrders.Where(x =>
                            (x.CompletedDate ?? x.OrderDate) >= start &&
                            (x.CompletedDate ?? x.OrderDate) < start.AddMonths(1))
                    )
                })
                .ToList();

            var completedThisMonth = completedOrders
                .Where(x =>
                    (x.CompletedDate ?? x.OrderDate) >= monthStart &&
                    (x.CompletedDate ?? x.OrderDate) < nextMonthStart);

var completedReturnOrderIds = _context.ReturnRequests
    .Where(x => x.Status == "Đã hoàn tất")
    .Select(x => x.OrderId)
    .Distinct()
    .ToList();

var completedOrdersNotReturned = completedOrders
    .Where(x => !completedReturnOrderIds.Contains(x.Id));
            var vm = new AdminDashboardViewModel
            {
                TotalProducts = _context.Products.Count(),
                TotalCategories = _context.Categories.Count(),
                TotalUsers = _context.Users.Count(),

                TotalOrders = ordersQuery.Count(),
                PendingOrders = ordersQuery.Count(x => x.OrderStatus == "Pending"),
                CompletedOrders = completedOrders.Count(),

                // Đếm theo biến thể mới đúng nghiệp vụ tồn kho.
                LowStockProducts = _context.ProductVariants
                    .Count(x => x.IsActive && x.Stock > 0 && x.Stock <= 5),

                OutOfStockProducts = _context.ProductVariants
                    .Count(x => x.IsActive && x.Stock <= 0),

                LowStockVariants = _context.ProductVariants
                    .Count(x => x.IsActive && x.Stock > 0 && x.Stock <= 5),

                OutOfStockVariants = _context.ProductVariants
                    .Count(x => x.IsActive && x.Stock <= 0),
                TotalContacts = _context.Contacts.Count(),
                TotalTickets = _context.SupportTickets.Count(),

                RevenueCompleted = GetNetRevenue(completedOrders),

                OrdersThisMonth = ordersQuery.Count(x =>
                    x.OrderDate >= monthStart &&
                    x.OrderDate < nextMonthStart),

                RevenueThisMonth = GetNetRevenue(completedThisMonth),

                RevenueChartLabels = revenueChart
                    .Select(x => x.Label)
                    .ToList(),

                RevenueChartValues = revenueChart
                    .Select(x => x.Revenue)
                    .ToList(),

                LatestOrders = ordersQuery
                    .OrderByDescending(x => x.OrderDate)
                    .Take(5)
                    .ToList(),

                // Giữ lại list cũ để View cũ không lỗi, nhưng dashboard nên dùng LowStockVariantItems.
                LowStockItems = new List<Product>(),

                OutOfStockItems = new List<Product>(),

                LowStockVariantItems = _context.ProductVariants
                    .Include(x => x.Product)
                    .Where(x =>
                        x.IsActive &&
                        x.Stock > 0 &&
                        x.Stock <= 5 &&
                        x.Product != null &&
                        x.Product.Status == "Active")
                    .OrderBy(x => x.Stock)
                    .ThenBy(x => x.ProductId)
                    .Take(5)
                    .Select(x => new StockVariantWarningViewModel
                    {
                        ProductId = x.ProductId,
                        ProductName = x.Product != null ? x.Product.Name : "",
                        ProductSlug = x.Product != null ? x.Product.Slug : null,
                        ProductImage = x.Product != null
                            ? "/" + x.Product.ImageFolder + "/" + x.Product.Image
                            : "/images/no-image.png",
                        ColorName = x.ColorName,
                        WeightName = x.WeightName,
                        DimensionName = x.DimensionName,
                        Stock = x.Stock
                    })
                    .ToList(),

                OutOfStockVariantItems = _context.ProductVariants
                    .Include(x => x.Product)
                    .Where(x =>
                        x.IsActive &&
                        x.Stock <= 0 &&
                        x.Product != null &&
                        x.Product.Status == "Active")
                    .OrderBy(x => x.ProductId)
                    .ThenBy(x => x.Id)
                    .Take(5)
                    .Select(x => new StockVariantWarningViewModel
                    {
                        ProductId = x.ProductId,
                        ProductName = x.Product != null ? x.Product.Name : "",
                        ProductSlug = x.Product != null ? x.Product.Slug : null,
                        ProductImage = x.Product != null
                            ? "/" + x.Product.ImageFolder + "/" + x.Product.Image
                            : "/images/no-image.png",
                        ColorName = x.ColorName,
                        WeightName = x.WeightName,
                        DimensionName = x.DimensionName,
                        Stock = x.Stock
                    })
                    .ToList(),

               TopSellingProducts = (
    from detail in _context.OrderDetails
    join order in completedOrdersNotReturned
        on detail.OrderId equals order.Id
    group detail by new
    {
        detail.ProductId,
        detail.ProductName,
        detail.ProductImage
    }
    into g
    select new TopSellingProductViewModel
    {
        ProductId = g.Key.ProductId,
        ProductName = g.Key.ProductName,
        ProductImage = g.Key.ProductImage,
        TotalSold = g.Sum(x => x.Quantity),
        Revenue = g.Sum(x => x.Price * x.Quantity)
    }
)
.OrderByDescending(x => x.TotalSold)
.ThenByDescending(x => x.Revenue)
.Take(5)
.ToList()
            };

            return View(vm);
        }

        public async Task<IActionResult> ExportRevenueReport(DateTime? fromDate, DateTime? toDate)
        {
            if (!IsAdminOrStaff())
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            var orders = _context.Orders
                .Where(x => x.OrderStatus == "Completed")
                .AsQueryable();

            if (fromDate.HasValue)
            {
                orders = orders.Where(x => x.OrderDate >= fromDate.Value.Date);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);
                orders = orders.Where(x => x.OrderDate < endDate);
            }

            var orderList = orders
                .OrderByDescending(x => x.OrderDate)
                .ToList();

            var orderIds = orderList
                .Select(x => x.Id)
                .ToList();

            var returnList = GetCompletedReturnsForOrders(orderIds);

            var reportData = orderList
                .Select(order =>
                {
                    var refundAmount = CalculateReturnDeductionForOrder(order, returnList);

                    var netRevenue = order.TotalMoney - refundAmount;

                    if (netRevenue < 0)
                    {
                        netRevenue = 0;
                    }

                    return new
                    {
                        order.Id,
                        order.FullName,
                        order.OrderDate,
                        order.CompletedDate,
                        order.TotalMoney,
                        RefundAmount = refundAmount,
                        NetRevenue = netRevenue,
                        order.OrderStatus
                    };
                })
                .ToList();

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Bao cao doanh thu");

            worksheet.Cell(1, 1).Value = "BÁO CÁO DOANH THU";
            worksheet.Range(1, 1, 1, 8).Merge();
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;
            worksheet.Cell(1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            worksheet.Cell(3, 1).Value = "Từ ngày";
            worksheet.Cell(3, 2).Value = fromDate?.ToString("dd/MM/yyyy") ?? "Tất cả";

            worksheet.Cell(4, 1).Value = "Đến ngày";
            worksheet.Cell(4, 2).Value = toDate?.ToString("dd/MM/yyyy") ?? "Tất cả";

            worksheet.Cell(6, 1).Value = "Mã đơn";
            worksheet.Cell(6, 2).Value = "Khách hàng";
            worksheet.Cell(6, 3).Value = "Ngày đặt";
            worksheet.Cell(6, 4).Value = "Ngày hoàn thành";
            worksheet.Cell(6, 5).Value = "Trạng thái";
            worksheet.Cell(6, 6).Value = "Doanh thu gốc";
            worksheet.Cell(6, 7).Value = "Tiền hoàn/trả";
            worksheet.Cell(6, 8).Value = "Doanh thu thực tế";

            var headerRange = worksheet.Range(6, 1, 6, 8);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Fill.BackgroundColor = XLColor.LightGray;
            headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

            var row = 7;

            foreach (var item in reportData)
            {
                worksheet.Cell(row, 1).Value = item.Id;
                worksheet.Cell(row, 2).Value = item.FullName;
                worksheet.Cell(row, 3).Value = item.OrderDate.ToString("dd/MM/yyyy HH:mm");
                worksheet.Cell(row, 4).Value = item.CompletedDate?.ToString("dd/MM/yyyy HH:mm") ?? "";
                worksheet.Cell(row, 5).Value = "Hoàn thành";
                worksheet.Cell(row, 6).Value = item.TotalMoney;
                worksheet.Cell(row, 7).Value = item.RefundAmount;
                worksheet.Cell(row, 8).Value = item.NetRevenue;

                worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
                worksheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
                worksheet.Cell(row, 8).Style.NumberFormat.Format = "#,##0";

                row++;
            }

            worksheet.Cell(row + 1, 5).Value = "Tổng:";
            worksheet.Cell(row + 1, 5).Style.Font.Bold = true;

            worksheet.Cell(row + 1, 6).Value = reportData.Sum(x => x.TotalMoney);
            worksheet.Cell(row + 1, 7).Value = reportData.Sum(x => x.RefundAmount);
            worksheet.Cell(row + 1, 8).Value = reportData.Sum(x => x.NetRevenue);

            worksheet.Range(row + 1, 6, row + 1, 8).Style.Font.Bold = true;
            worksheet.Range(row + 1, 6, row + 1, 8).Style.NumberFormat.Format = "#,##0";

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            var content = stream.ToArray();

            var fileName = $"BaoCaoDoanhThu_{DateTime.Now:yyyyMMddHHmmss}.xlsx";

            var fromText = fromDate?.ToString("dd/MM/yyyy") ?? "tất cả";
            var toText = toDate?.ToString("dd/MM/yyyy") ?? "tất cả";

            await _activityLogService.LogAsync(
                "Export",
                "Báo cáo thống kê",
                "RevenueReport",
                null,
                $"Xuất Excel báo cáo doanh thu từ ngày {fromText} đến ngày {toText}. Tổng số đơn: {reportData.Count}, doanh thu thực tế: {reportData.Sum(x => x.NetRevenue):N0}₫"
            );

            return File(
                content,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
    }
}