using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class OrderDetail
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public int ProductId { get; set; }

        public int? ProductVariantId { get; set; }

        [Required]
        [StringLength(300)]
        public string ProductName { get; set; } = "";

        [StringLength(300)]
        public string? ProductImage { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [StringLength(100)]
        public string? SelectedColor { get; set; }

        [StringLength(100)]
        public string? SelectedWeight { get; set; }

        [StringLength(100)]
        public string? SelectedDimension { get; set; }

        public int Quantity { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Column(TypeName = "decimal(29,2)")]
        public decimal LineTotal { get; private set; }

        public Order? Order { get; set; }

        public Product? Product { get; set; }

        public ProductVariant? ProductVariant { get; set; }
    }
}