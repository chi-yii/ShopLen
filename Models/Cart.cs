using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class Cart
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public virtual User? User { get; set; }

        public virtual ICollection<CartItem> CartItems { get; set; }
            = new List<CartItem>();
    }
}