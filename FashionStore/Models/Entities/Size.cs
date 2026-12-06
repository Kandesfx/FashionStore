using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Kích cỡ chuẩn (S, M, L, XL hoặc 28, 30, 32...)
    /// </summary>
    public class Size
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Mã size là bắt buộc")]
        [StringLength(30)]
        [Display(Name = "Mã size")]
        public string SizeCode { get; set; }

        [StringLength(50)]
        [Display(Name = "Tên hiển thị")]
        public string SizeName { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Nhóm size")]
        public string SizeGroup { get; set; } = "Top"; // Top, Bottom, Footwear, FreeSize

        [Required]
        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; } = 0;

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<ProductVariant> ProductVariants { get; set; }
    }
}
