using System.ComponentModel.DataAnnotations;
using KitaShop.Models;

namespace KitaShop.ViewModels
{
    public class OrderLookupViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập mã đơn hàng.")]
        [Display(Name = "Mã đơn hàng")]
        public string OrderCode { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại đặt hàng.")]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; } = "";

        public Order? Order { get; set; }

        public List<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}