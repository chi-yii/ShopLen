using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class ProductApplication
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        public string Name { get; set; } = "";

        [Required, StringLength(150)]
        public string Slug { get; set; } = "";

        [StringLength(500)]
        public string? Description { get; set; }

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public ICollection<ProductApplicationProduct> ProductApplicationProducts { get; set; } = new List<ProductApplicationProduct>();
    }
}