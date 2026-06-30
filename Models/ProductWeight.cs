using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class ProductWeight
    {
        public int Id { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required, StringLength(50)]
        public string WeightValue { get; set; } = "";

        public bool IsActive { get; set; } = true;

        public int SortOrder { get; set; } = 0;

        [ForeignKey(nameof(ProductId))]
        public Product? Product { get; set; }
    }
}