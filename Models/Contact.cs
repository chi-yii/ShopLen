using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class Contact
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [StringLength(200)]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [StringLength(200)]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập nội dung")]
        public string Message { get; set; } = "";

        public string? Reply { get; set; }

        public bool IsReplied { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}