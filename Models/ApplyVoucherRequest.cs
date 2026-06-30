namespace KitaShop.ViewModels
{
    public class ApplyVoucherRequest
    {
        public string Code { get; set; } = "";
        public decimal SubTotal { get; set; }
        public decimal ShippingFee { get; set; }
    }
}