using System.ComponentModel.DataAnnotations;

namespace KitaShop.ViewModels
{
    public class EditUserViewModel
    {
        public int Id { get; set; }

        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
        [StringLength(200)]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [StringLength(200)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [StringLength(50)]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
        [StringLength(300)]
        public string Address { get; set; } = "";

        [StringLength(300)]
        public string? AddressDetail { get; set; }

        [StringLength(20)]
        public string? ProvinceCode { get; set; }

        [StringLength(20)]
        public string? DistrictCode { get; set; }

        [StringLength(20)]
        public string? WardCode { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
        public string Role { get; set; } = "User";

        public bool IsDeleted { get; set; }
    }
}