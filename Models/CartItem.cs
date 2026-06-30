namespace KitaShop.Models
{
    public class CartItem
    {
        public int Id { get; set; }

        public int CartId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }

        public string? SelectedColor { get; set; }

        public string? SelectedWeight { get; set; }

        public string? SelectedDimension { get; set; }

        public virtual Cart? Cart { get; set; }

        public virtual Product? Product { get; set; }
    }
}