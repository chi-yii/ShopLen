using System.ComponentModel.DataAnnotations;

namespace KitaShop.Models
{
    public class News
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tiêu đề tin tức.")]
        [StringLength(300, ErrorMessage = "Tiêu đề không được vượt quá 300 ký tự.")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập slug.")]
        [StringLength(300, ErrorMessage = "Slug không được vượt quá 300 ký tự.")]
        public string Slug { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng chọn ảnh bài viết.")]
        [StringLength(300, ErrorMessage = "Tên ảnh không được vượt quá 300 ký tự.")]
        public string Image { get; set; } = "default-news.jpg";

        [StringLength(100, ErrorMessage = "Danh mục không được vượt quá 100 ký tự.")]
        public string? Category { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mô tả ngắn.")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Vui lòng nhập nội dung bài viết.")]
        public string Content { get; set; } = "";

        public DateTime CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }
    }
}