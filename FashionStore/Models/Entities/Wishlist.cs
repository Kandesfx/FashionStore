using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Danh sách sản phẩm yêu thích của người dùng
    /// </summary>
    public class Wishlist
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("User")]
        public int UserId { get; set; }

        public virtual User User { get; set; }

        [Required]
        [ForeignKey("Product")]
        public int ProductId { get; set; }

        public virtual Product Product { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày thêm")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;
    }
}
