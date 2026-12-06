using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Thương hiệu / Hãng thời trang
    /// </summary>
    public class Brand
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên thương hiệu là bắt buộc")]
        [StringLength(100)]
        [Display(Name = "Tên thương hiệu")]
        public string BrandName { get; set; }

        [StringLength(150)]
        [Display(Name = "Slug")]
        public string Slug { get; set; }

        [StringLength(255)]
        [Display(Name = "Logo")]
        public string LogoUrl { get; set; }

        [StringLength(100)]
        [Display(Name = "Xuất xứ")]
        public string OriginCountry { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Required]
        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; } = 0;

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }

        // Navigation properties
        public virtual ICollection<Product> Products { get; set; }
    }
}
