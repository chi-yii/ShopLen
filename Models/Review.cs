using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class Review
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int UserId { get; set; }

        public int Rating { get; set; }

        [Required]
        public string Comment { get; set; } = "";

        public DateTime CreatedDate { get; set; }

        public Product? Product { get; set; }
        public User? User { get; set; }
    }
}