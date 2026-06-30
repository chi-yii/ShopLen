using KitaShop.Models;

namespace KitaShop.ViewModels
{
    public class AdminSupportInboxViewModel
    {
        public List<SupportTicket> Tickets { get; set; } = new();
        public SupportTicket? ActiveTicket { get; set; }
        public List<SupportMessage> Messages { get; set; } = new();
        public SupportReplyViewModel ReplyForm { get; set; } = new();
        public string? StatusFilter { get; set; }
        public string? Keyword { get; set; }
    }
}