using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace KitaShop.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
        [StringLength(300, ErrorMessage = "Tên sản phẩm không được vượt quá 300 ký tự.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập slug.")]
        [StringLength(300, ErrorMessage = "Slug không được vượt quá 300 ký tự.")]
        public string Slug { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập giá bán.")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Giá bán phải lớn hơn 0.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá cũ không được âm.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal OldPrice { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ảnh đại diện.")]
        [StringLength(300, ErrorMessage = "Tên ảnh không được vượt quá 300 ký tự.")]
        public string Image { get; set; } = "default.jpg";

        [Required(ErrorMessage = "Vui lòng nhập thư mục ảnh.")]
        [StringLength(100, ErrorMessage = "Thư mục ảnh không được vượt quá 100 ký tự.")]
        public string ImageFolder { get; set; } = "products";

        [Required(ErrorMessage = "Vui lòng nhập mô tả ngắn.")]
        public string Description { get; set; } = "";

        public string? Detail { get; set; }

        public string? Specification { get; set; }

        public string? Usage { get; set; }

        public string? Note { get; set; }

      
        [Range(0, int.MaxValue, ErrorMessage = "Tồn kho không được âm.")]
        public int Stock { get; set; }

        public bool IsFeatured { get; set; }

        public bool IsNew { get; set; }

        public bool IsSale { get; set; }

        [Range(0, 5, ErrorMessage = "Đánh giá phải nằm trong khoảng từ 0 đến 5.")]
        [Column(TypeName = "decimal(3,2)")]
        public decimal Rating { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Số lượt đánh giá không được âm.")]
        public int ReviewCount { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
        [StringLength(50, ErrorMessage = "Trạng thái không được vượt quá 50 ký tự.")]
        public string Status { get; set; } = "Active";

        public DateTime CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục.")]
        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        public ICollection<ProductColor> ProductColors { get; set; } = new List<ProductColor>();

        public ICollection<ProductWeight> ProductWeights { get; set; } = new List<ProductWeight>();

        public ICollection<ProductDimension> ProductDimensions { get; set; } = new List<ProductDimension>();
        public ICollection<ProductVariant> ProductVariants { get; set; } = new List<ProductVariant>();
    }
}