using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class ActivityLog
    {
        public int Id { get; set; }

        public int? UserId { get; set; }

        [StringLength(100)]
        public string? Username { get; set; }

        [StringLength(50)]
        public string? Role { get; set; }

        [Required]
        [StringLength(50)]
        public string ActionType { get; set; } = "";

        [Required]
        [StringLength(100)]
        public string ModuleName { get; set; } = "";

        [StringLength(100)]
        public string? EntityName { get; set; }

        public int? EntityId { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        public string? OldValue { get; set; }

        public string? NewValue { get; set; }

        [StringLength(100)]
        public string? IpAddress { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public User? User { get; set; }
    }
}