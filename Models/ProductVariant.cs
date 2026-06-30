using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class ProductVariant
    {
        public int Id { get; set; }

        public int ProductId { get; set; }

        [StringLength(100)]
        public string ColorName { get; set; } = "";

        [StringLength(100)]
        public string WeightName { get; set; } = "";

        [StringLength(100)]
        public string DimensionName { get; set; } = "";

        [Range(0, int.MaxValue, ErrorMessage = "Tồn kho không được âm.")]
        public int Stock { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public DateTime? UpdatedDate { get; set; }

        public Product? Product { get; set; }

        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}