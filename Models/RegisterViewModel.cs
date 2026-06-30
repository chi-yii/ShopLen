using System.ComponentModel.DataAnnotations;

namespace KitaShop.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [MinLength(3, ErrorMessage = "Mật khẩu tối thiểu 3 ký tự")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng 0 và gồm đúng 10 chữ số")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn tỉnh/thành")]
        public string? ProvinceCode { get; set; }

       
        public string? DistrictCode { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn phường/xã")]
        public string? WardCode { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ chi tiết")]
        public string? AddressDetail { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ đầy đủ")]
        public string Address { get; set; } = "";
    }
}