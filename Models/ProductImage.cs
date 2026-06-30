using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class ProductImage
    {
        public int Id { get; set; }
        public int ProductId { get; set; }

        [Required, StringLength(300)]
        public string Image { get; set; } = "";

        public int SortOrder { get; set; }
    }
}