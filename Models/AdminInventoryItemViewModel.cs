namespace KitaShop.ViewModels
{
    public class AdminInventoryItemViewModel
    {
        public int ProductId { get; set; }

        public string Name { get; set; } = "";

        public string Slug { get; set; } = "";

        public string Image { get; set; } = "default.jpg";

        public string ImageFolder { get; set; } = "products";

        public string CategoryName { get; set; } = "";

        public int Stock { get; set; }

        public string ProductStatus { get; set; } = "";

        public string StockStatus { get; set; } = "";
    }
}