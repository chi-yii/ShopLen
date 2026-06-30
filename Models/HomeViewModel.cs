using KitaShop.Models;

namespace KitaShop.ViewModels
{
    public class HomeViewModel
    {
        public List<Category> Categories { get; set; } = new();
        public List<Product> FeaturedProducts { get; set; } = new();
        public List<Product> SaleProducts { get; set; } = new();
        public List<Product> NewProducts { get; set; } = new();
        public List<News> NewsList { get; set; } = new();
        public Setting? Settings { get; set; }
    }
}