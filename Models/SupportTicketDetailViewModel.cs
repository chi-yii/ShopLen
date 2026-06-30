using KitaShop.Models;

namespace KitaShop.ViewModels
{
    public class SupportTicketDetailViewModel
    {
        public SupportTicket Ticket { get; set; } = new();
        public List<SupportMessage> Messages { get; set; } = new();
        public SupportReplyViewModel ReplyForm { get; set; } = new();
    }
}