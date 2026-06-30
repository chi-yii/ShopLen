using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class ProductColor
    {
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required, StringLength(100)]
        public string ColorName { get; set; } = "";

        [StringLength(300)]
        public string? PreviewImage { get; set; }

        public bool IsActive { get; set; } = true;

        public int SortOrder { get; set; } = 0;

        [ForeignKey(nameof(ProductId))]
        public Product? Product { get; set; }
        public int ColorStock { get; set; } = 0;
    }
}