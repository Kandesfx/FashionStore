using System.ComponentModel.DataAnnotations;

namespace FashionStore.Models.ViewModels
{
    public class ProductViewModel
    {
        public int Id { get; set; }
        
        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc")]
        [Display(Name = "Tên sản phẩm")]
        public string ProductName { get; set; }
        
        [Display(Name = "Mô tả")]
        public string Description { get; set; }
        
        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Giá")]
        public decimal Price { get; set; }
        
        [Display(Name = "Giá khuyến mãi")]
        public decimal? DiscountPrice { get; set; }
        
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn danh mục")]
        [Display(Name = "Danh mục")]
        public int CategoryId { get; set; }

        [Display(Name = "Thương hiệu / Hãng")]
        public int? BrandId { get; set; }

        [Display(Name = "Chất liệu")]
        public int? MaterialId { get; set; }

        [Display(Name = "Đối tượng / Giới tính")]
        public string TargetGender { get; set; }

        [Display(Name = "Mùa / Phong cách")]
        public string Season { get; set; }

        [Display(Name = "Mã SKU")]
        public string SKU { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giá vốn")]
        public decimal? CostPrice { get; set; }
        
        [Display(Name = "Hình ảnh")]
        public string ImageUrl { get; set; }

        [Display(Name = "Hình ảnh chi tiết 1")]
        public string Detail1 { get; set; }

        [Display(Name = "Hình ảnh chi tiết 2")]
        public string Detail2 { get; set; }
        
        [Required]
        [Range(0, int.MaxValue)]
        [Display(Name = "Tồn kho")]
        public int Stock { get; set; }
        
        [Display(Name = "Sản phẩm nổi bật")]
        public bool Featured { get; set; }
        
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }
        
        // Additional properties for display
        public string CategoryName { get; set; }
        public decimal FinalPrice => DiscountPrice ?? Price;

        // Variants (size, color, SKU, price, stock)
        public System.Collections.Generic.List<ProductVariantInput> Variants { get; set; } = new System.Collections.Generic.List<ProductVariantInput>();

        // Product gallery images (ProductImage table)
        public System.Collections.Generic.List<ProductImageInput> GalleryImages { get; set; } = new System.Collections.Generic.List<ProductImageInput>();
    }

    public class ProductVariantInput
    {
        public string SKU { get; set; }
        public int? SizeId { get; set; }
        public int? ColorId { get; set; }
        public string Size { get; set; }
        public string Color { get; set; }
        public decimal? Price { get; set; }
        public int Stock { get; set; }
    }

    public class ProductImageInput
    {
        public string ImageUrl { get; set; }
        public int? ColorId { get; set; }
        public string AltText { get; set; }
        public bool IsPrimary { get; set; }
        public int DisplayOrder { get; set; }
    }
}

