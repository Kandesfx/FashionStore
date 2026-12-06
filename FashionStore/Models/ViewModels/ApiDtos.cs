using System.ComponentModel.DataAnnotations;

namespace FashionStore.Models.ViewModels
{
    public class ProductApiRequest
    {
        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc.")]
        [StringLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự.")]
        public string ProductName { get; set; }

        [StringLength(2000)]
        public string Description { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá bán phải >= 0.")]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá khuyến mãi phải >= 0.")]
        public decimal? DiscountPrice { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá vốn phải >= 0.")]
        public decimal? CostPrice { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Danh mục (CategoryId) không hợp lệ.")]
        public int CategoryId { get; set; }

        public int? BrandId { get; set; }
        public int? MaterialId { get; set; }

        [StringLength(30)]
        public string TargetGender { get; set; }

        [StringLength(50)]
        public string Season { get; set; }

        [StringLength(50)]
        public string SKU { get; set; }

        [StringLength(255)]
        public string ImageUrl { get; set; }

        [StringLength(255)]
        public string Detail1 { get; set; }

        [StringLength(255)]
        public string Detail2 { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Tồn kho phải >= 0.")]
        public int Stock { get; set; }

        public bool Featured { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CategoryApiRequest
    {
        [Required(ErrorMessage = "Tên danh mục là bắt buộc.")]
        [StringLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự.")]
        public string CategoryName { get; set; }

        [StringLength(200)]
        public string Slug { get; set; }

        [StringLength(500)]
        public string Description { get; set; }

        public int? ParentCategoryId { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Thứ tự hiển thị phải >= 0.")]
        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
