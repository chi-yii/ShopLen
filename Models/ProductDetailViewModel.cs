using KitaShop.Models;

namespace KitaShop.ViewModels
{
    public class ProductDetailViewModel
    {
        public Product Product { get; set; } = null!;

        public List<ProductImage> ProductImages { get; set; } = new();
        public List<ProductColor> Colors { get; set; } = new();
        public List<ProductWeight> Weights { get; set; } = new();
        public List<ProductDimension> Dimensions { get; set; } = new();
        public List<Product> RelatedProducts { get; set; } = new();

        // Đánh giá sản phẩm
        public List<Review> Reviews { get; set; } = new();
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
        public List<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
    }
}