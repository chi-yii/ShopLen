namespace KitaShop.Models
{
    public class UserVoucher
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int VoucherId { get; set; }
        public DateTime SavedDate { get; set; } = DateTime.Now;
        public bool IsUsed { get; set; } = false;

        public virtual User? User { get; set; }
        public virtual Voucher? Voucher { get; set; }
    }
}