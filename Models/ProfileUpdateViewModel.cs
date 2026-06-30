using System.ComponentModel.DataAnnotations;

namespace KitaShop.ViewModels
{
    public class ProfileUpdateViewModel
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và gồm đúng 10 chữ số")]
        public string Phone { get; set; } = "";

        public string Address { get; set; } = "";

        [StringLength(20)]
        public string? ProvinceCode { get; set; }

        [StringLength(20)]
        public string? DistrictCode { get; set; }

        [StringLength(20)]
        public string? WardCode { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ chi tiết")]
        [StringLength(300)]
        public string? AddressDetail { get; set; }

        public string Role { get; set; } = "";
        public DateTime CreatedDate { get; set; }
        public string? Avatar { get; set; }
    }
}