using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên danh mục.")]
        [StringLength(200, ErrorMessage = "Tên danh mục không được vượt quá 200 ký tự.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập slug.")]
        [StringLength(200, ErrorMessage = "Slug không được vượt quá 200 ký tự.")]
        public string Slug { get; set; } = "";

        [StringLength(300, ErrorMessage = "Tên ảnh không được vượt quá 300 ký tự.")]
        public string? Image { get; set; }

        public string? Description { get; set; }

        public DateTime CreatedDate { get; set; }
    }
}