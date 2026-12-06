using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Chi tiết dòng hàng nhập kho
    /// </summary>
    public class StockReceiptDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("StockReceipt")]
        public int StockReceiptId { get; set; }

        public virtual StockReceipt StockReceipt { get; set; }

        [Required]
        [ForeignKey("Product")]
        public int ProductId { get; set; }

        public virtual Product Product { get; set; }

        [ForeignKey("ProductVariant")]
        public int? ProductVariantId { get; set; }

        public virtual ProductVariant ProductVariant { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Số lượng nhập phải lớn hơn 0")]
        [Display(Name = "Số lượng")]
        public int Quantity { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Giá nhập đơn vị")]
        public decimal UnitCost { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Thành tiền")]
        public decimal SubTotal { get; set; }
    }
}
