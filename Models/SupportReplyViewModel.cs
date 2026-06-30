using System.ComponentModel.DataAnnotations;

namespace KitaShop.ViewModels
{
    public class SupportReplyViewModel
    {
        public int TicketId { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập nội dung phản hồi.")]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;
    }
}