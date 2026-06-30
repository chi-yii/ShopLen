using KitaShop.Models;

namespace KitaShop.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalCategories { get; set; }
        public int TotalUsers { get; set; }
        public int TotalOrders { get; set; }

        public int PendingOrders { get; set; }
        public int CompletedOrders { get; set; }

        // Giữ lại để không lỗi View cũ
        public int LowStockProducts { get; set; }
        public int OutOfStockProducts { get; set; }

        // Thống kê đúng theo biến thể
        public int LowStockVariants { get; set; }
        public int OutOfStockVariants { get; set; }

        public int TotalContacts { get; set; }
        public int TotalTickets { get; set; }

        public decimal RevenueCompleted { get; set; }
        public decimal RevenueThisMonth { get; set; }

        public int OrdersThisMonth { get; set; }

        public List<Order> LatestOrders { get; set; } = new();

        // Giữ lại để không lỗi View cũ
        public List<Product> LowStockItems { get; set; } = new();
        public List<Product> OutOfStockItems { get; set; } = new();

        // Danh sách cảnh báo kho đúng nghiệp vụ theo biến thể
        public List<StockVariantWarningViewModel> LowStockVariantItems { get; set; } = new();
        public List<StockVariantWarningViewModel> OutOfStockVariantItems { get; set; } = new();

        public List<string> RevenueChartLabels { get; set; } = new();
        public List<decimal> RevenueChartValues { get; set; } = new();

        public List<TopSellingProductViewModel> TopSellingProducts { get; set; } = new();
    }

    public class StockVariantWarningViewModel
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = "";

        public string? ProductSlug { get; set; }

        public string ProductImage { get; set; } = "/images/no-image.png";

        public string? ColorName { get; set; }

        public string? WeightName { get; set; }

        public string? DimensionName { get; set; }

        public int Stock { get; set; }

        public string VariantText
        {
            get
            {
                var parts = new List<string>();

                if (!string.IsNullOrWhiteSpace(ColorName))
                {
                    parts.Add($"Màu: {ColorName}");
                }

                if (!string.IsNullOrWhiteSpace(WeightName))
                {
                    parts.Add($"KL: {WeightName}");
                }

                if (!string.IsNullOrWhiteSpace(DimensionName))
                {
                    parts.Add($"Size: {DimensionName}");
                }

                return parts.Any()
                    ? string.Join(" - ", parts)
                    : "Mặc định";
            }
        }
    }
}