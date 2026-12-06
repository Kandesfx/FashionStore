using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Màu sắc chuẩn kèm mã Hex
    /// </summary>
    public class Color
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên màu là bắt buộc")]
        [StringLength(50)]
        [Display(Name = "Tên màu")]
        public string ColorName { get; set; }

        [StringLength(20)]
        [Display(Name = "Mã màu Hex")]
        public string HexCode { get; set; }

        [Required]
        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; } = 0;

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        // Navigation properties
        public virtual ICollection<ProductVariant> ProductVariants { get; set; }
        public virtual ICollection<ProductImage> ProductImages { get; set; }
    }
}
