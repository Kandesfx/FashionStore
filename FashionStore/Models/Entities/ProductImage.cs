using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Thư viện ảnh sản phẩm (có thể gắn theo màu hoặc biến thể)
    /// </summary>
    public class ProductImage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Product")]
        public int ProductId { get; set; }

        public virtual Product Product { get; set; }

        [ForeignKey("Color")]
        public int? ColorId { get; set; }

        public virtual Color Color { get; set; }

        [ForeignKey("ProductVariant")]
        public int? ProductVariantId { get; set; }

        public virtual ProductVariant ProductVariant { get; set; }

        [Required]
        [StringLength(255)]
        [Display(Name = "Đường dẫn ảnh")]
        public string ImageUrl { get; set; }

        [StringLength(255)]
        [Display(Name = "Alt text")]
        public string AltText { get; set; }

        [Required]
        [Display(Name = "Ảnh chính")]
        public bool IsPrimary { get; set; } = false;

        [Required]
        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; } = 0;

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
