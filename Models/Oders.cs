using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class Order
    {
        public int Id { get; set; }

        public int? UserId { get; set; }

        [Required, StringLength(200)]
        public string FullName { get; set; } = "";

        [Required, StringLength(50)]
        public string Phone { get; set; } = "";

        [Required, StringLength(300)]
        public string Address { get; set; } = "";

        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingFee { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalMoney { get; set; }

        [Required, StringLength(50)]
        public string OrderStatus { get; set; } = "Pending";

        [Required, StringLength(50)]
        public string PaymentStatus { get; set; } = "Unpaid";

        [Required, StringLength(50)]
        public string PaymentMethod { get; set; } = "COD";

        [StringLength(100)]
        public string? TrackingNumber { get; set; }

        public DateTime? CompletedDate { get; set; }
        [StringLength(100)]
public string? ShippingProvider { get; set; }

public DateTime? ShippedDate { get; set; }

public DateTime? DeliveredDate { get; set; }

[StringLength(50)]
public string? CancelledBy { get; set; } // Customer / Staff / Admin

[StringLength(500)]
public string? CancelReason { get; set; }

[StringLength(500)]
public string? CancelNote { get; set; }

public DateTime? CancelledDate { get; set; }

public string? Note { get; set; }

        [StringLength(50)]
        public string? VoucherCode { get; set; }

        public DateTime OrderDate { get; set; }
        public DateTime? UpdatedDate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal ShippingDiscountAmount { get; set; }
    }
}