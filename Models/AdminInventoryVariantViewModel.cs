namespace KitaShop.ViewModels
{
    public class AdminInventoryVariantViewModel
    {
        public int VariantId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = "";

        public string Slug { get; set; } = "";

        public string Image { get; set; } = "default.jpg";

        public string ImageFolder { get; set; } = "products";

        public string? ColorPreviewImage { get; set; }

        public string CategoryName { get; set; } = "";

        public string ColorName { get; set; } = "";

        public string WeightName { get; set; } = "";

        public string DimensionName { get; set; } = "";

        public int Stock { get; set; }

        public string StockStatus { get; set; } = "";
    }
}