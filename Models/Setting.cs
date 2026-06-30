using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class Setting
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string ShopName { get; set; } = "";

        [Required, StringLength(50)]
        public string Hotline { get; set; } = "";

        [Required, StringLength(200)]
        public string Email { get; set; } = "";

        [Required, StringLength(300)]
        public string Address { get; set; } = "";

        [StringLength(300)]
        public string? Logo { get; set; }

        public string? Description { get; set; }

        [StringLength(200)]
        public string? BankName { get; set; }

        [StringLength(100)]
        public string? BankAccount { get; set; }

        [StringLength(200)]
        public string? BankOwner { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal FreeShipFrom { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShipFee { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}