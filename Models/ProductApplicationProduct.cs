namespace KitaShop.Models
{
    public class ProductApplicationProduct
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        public int ApplicationId { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public Product? Product { get; set; }

        public ProductApplication? Application { get; set; }
    }
}