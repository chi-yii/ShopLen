using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
        [StringLength(100, ErrorMessage = "Tên đăng nhập không được vượt quá 100 ký tự.")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [StringLength(255, ErrorMessage = "Mật khẩu không được vượt quá 255 ký tự.")]
        public string PasswordHash { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [StringLength(200, ErrorMessage = "Email không được vượt quá 200 ký tự.")]
        [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
        [StringLength(200, ErrorMessage = "Họ và tên không được vượt quá 200 ký tự.")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
        [StringLength(50, ErrorMessage = "Số điện thoại không được vượt quá 50 ký tự.")]
        [RegularExpression(@"^0[0-9]{9}$", ErrorMessage = "Số điện thoại phải gồm 10 số và bắt đầu bằng số 0.")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
        [StringLength(300, ErrorMessage = "Địa chỉ không được vượt quá 300 ký tự.")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn vai trò.")]
        [StringLength(50, ErrorMessage = "Vai trò không được vượt quá 50 ký tự.")]
        public string Role { get; set; } = "User";

        public bool IsDeleted { get; set; }

        public DateTime CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public string? Avatar { get; set; }

        [StringLength(20, ErrorMessage = "Mã tỉnh/thành không được vượt quá 20 ký tự.")]
        public string? ProvinceCode { get; set; }

        [StringLength(20, ErrorMessage = "Mã quận/huyện không được vượt quá 20 ký tự.")]
        public string? DistrictCode { get; set; }

        [StringLength(20, ErrorMessage = "Mã phường/xã không được vượt quá 20 ký tự.")]
        public string? WardCode { get; set; }

        [StringLength(300, ErrorMessage = "Địa chỉ chi tiết không được vượt quá 300 ký tự.")]
        public string? AddressDetail { get; set; }
    }
}