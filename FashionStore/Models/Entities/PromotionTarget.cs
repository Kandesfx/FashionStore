using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Phạm vi áp dụng khuyến mãi (Toàn bộ, Danh mục, Thương hiệu, Sản phẩm)
    /// </summary>
    public class PromotionTarget
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Promotion")]
        public int PromotionId { get; set; }

        public virtual Promotion Promotion { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Loại đối tượng")]
        public string TargetType { get; set; } // All, Category, Brand, Product

        [Display(Name = "Mã đối tượng")]
        public int? TargetId { get; set; }
    }
}
