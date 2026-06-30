using KitaShop.Models;

namespace KitaShop.ViewModels
{
    public class ProductFilterViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<Category> Categories { get; set; } = new();

        public string? Keyword { get; set; }
        public int? CategoryId { get; set; }
        public string? CategorySlug { get; set; }

        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        public bool InStock { get; set; }
        public bool OnSale { get; set; }

        public string? Sort { get; set; }

        public int TotalProducts { get; set; }
    }
}