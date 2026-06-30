using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class NewsletterSubscriber
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        [EmailAddress]
        public string Email { get; set; } = "";

        public DateTime CreatedDate { get; set; }

        public bool IsActive { get; set; }
        
    }
}