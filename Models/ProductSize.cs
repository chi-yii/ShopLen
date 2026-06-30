using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class ProductSize
    {
        public int Id { get; set; }
        public int ProductId { get; set; }

        [Required, StringLength(50)]
        public string Size { get; set; } = "";
    }
}