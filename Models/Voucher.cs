using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class Voucher
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã khuyến mãi.")]
        [StringLength(50, ErrorMessage = "Mã khuyến mãi không được vượt quá 50 ký tự.")]
        public string Code { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn loại giảm giá.")]
        [StringLength(20, ErrorMessage = "Loại giảm giá không được vượt quá 20 ký tự.")]
        public string DiscountType { get; set; } = "Percent";

        [Required(ErrorMessage = "Vui lòng nhập giá trị giảm.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Giá trị giảm phải lớn hơn 0.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountValue { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Đơn tối thiểu không được âm.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal MinOrderValue { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giảm tối đa không được âm.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal? MaxDiscount { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số lượng mã.")]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng mã phải lớn hơn 0.")]
        public int Quantity { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượt đã dùng không được âm.")]
        public int UsedCount { get; set; }

        public bool IsActive { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public DateTime CreatedDate { get; set; }
        public bool RequireSaveToUse { get; set; }
    }
}