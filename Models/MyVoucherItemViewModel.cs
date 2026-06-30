namespace KitaShop.ViewModels
{
    public class MyVoucherItemViewModel
    {
        public int UserVoucherId { get; set; }

        public int VoucherId { get; set; }

        public string Code { get; set; } = "";

        public string DiscountType { get; set; } = "Percent";

        public decimal DiscountValue { get; set; }

        public decimal MinOrderValue { get; set; }

        public decimal? MaxDiscount { get; set; }

        public bool IsActive { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public DateTime SavedDate { get; set; }

        public bool IsUsed { get; set; }

        public int Quantity { get; set; }

        public int UsedCount { get; set; }

        public bool RequireSaveToUse { get; set; }
    }
}