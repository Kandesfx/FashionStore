using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionStore.Models.Entities
{
    public class OrderDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("Order")]
        public int OrderId { get; set; }

        public virtual Order Order { get; set; }

        [Required]
        [ForeignKey("Product")]
        public int ProductId { get; set; }

        public virtual Product Product { get; set; }

        [ForeignKey("ProductVariant")]
        public int? ProductVariantId { get; set; }

        public virtual ProductVariant ProductVariant { get; set; }

        [StringLength(50)]
        [Display(Name = "Kích cỡ")]
        public string Size { get; set; }

        [StringLength(50)]
        [Display(Name = "Màu sắc")]
        public string Color { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0")]
        [Display(Name = "Số lượng")]
        public int Quantity { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [DataType(DataType.Currency)]
        [Display(Name = "Đơn giá")]
        public decimal UnitPrice { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [DataType(DataType.Currency)]
        [Display(Name = "Thành tiền")]
        public decimal SubTotal { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giá vốn tại thời điểm bán")]
        public decimal? CostPrice { get; set; }
    }
}

