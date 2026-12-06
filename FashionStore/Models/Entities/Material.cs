using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Chất liệu vải / sản phẩm
    /// </summary>
    public class Material
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên chất liệu là bắt buộc")]
        [StringLength(100)]
        [Display(Name = "Tên chất liệu")]
        public string MaterialName { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<Product> Products { get; set; }
    }
}
