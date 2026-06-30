using System.ComponentModel.DataAnnotations;

namespace KitaShop.ViewModels
{
    public class NewsletterSubscribeViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = "";
    }
}