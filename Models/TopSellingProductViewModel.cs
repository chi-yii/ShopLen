namespace KitaShop.ViewModels
{
    public class TopSellingProductViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public string? ProductImage { get; set; }
        public int TotalSold { get; set; }
        public decimal Revenue { get; set; }
    }
}