using System.ComponentModel.DataAnnotations;

namespace KitaShop.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
        public string Address { get; set; } = "";

        public string? ProvinceCode { get; set; }
        public string? DistrictCode { get; set; }
        public string? WardCode { get; set; }
        public string? AddressDetail { get; set; }

        public string? VoucherCode { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán")]
        public string PaymentMethod { get; set; } = "COD";

        public string? Note { get; set; } = "";

        public List<CartItemViewModel> Items { get; set; } = new();

        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal ShippingDiscountAmount { get; set; }
        public decimal TotalMoney { get; set; }
        public decimal ShippingFeeOverride { get; set; }

        public string? SelectedProvinceName { get; set; }
    }
}