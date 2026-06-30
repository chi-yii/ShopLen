using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class SupportMessage
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Không tìm thấy mã yêu cầu hỗ trợ.")]
        public int TicketId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn người gửi.")]
        [StringLength(20, ErrorMessage = "Loại người gửi không được vượt quá 20 ký tự.")]
        public string SenderType { get; set; } = "User";

        [Required(ErrorMessage = "Vui lòng nhập nội dung tin nhắn.")]
        [StringLength(2000, ErrorMessage = "Nội dung tin nhắn không được vượt quá 2000 ký tự.")]
        public string Message { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [ForeignKey(nameof(TicketId))]
        public virtual SupportTicket? Ticket { get; set; }
    }
}