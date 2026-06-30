namespace KitaShop.ViewModels
{
    public class CartItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string ImageUrl { get; set; } = "";

        public string? SelectedColor { get; set; }
        public string? SelectedWeight { get; set; }
        public string? SelectedDimension { get; set; }
    }
}