using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FashionStore.Models.Entities
{
    /// <summary>
    /// Phiếu nhập kho từ nhà cung cấp
    /// </summary>
    public class StockReceipt
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Mã phiếu nhập")]
        public string ReceiptCode { get; set; }

        [Required]
        [ForeignKey("Supplier")]
        [Display(Name = "Nhà cung cấp")]
        public int SupplierId { get; set; }

        public virtual Supplier Supplier { get; set; }

        [ForeignKey("ReceivedBy")]
        public int? ReceivedByUserId { get; set; }

        public virtual User ReceivedBy { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày nhập")]
        public DateTime ReceiptDate { get; set; } = DateTime.Now;

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Tổng giá trị nhập")]
        public decimal TotalAmount { get; set; } = 0;

        [Required]
        [StringLength(30)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; } = "Draft"; // Draft, Completed, Cancelled

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }

        // Navigation properties
        public virtual ICollection<StockReceiptDetail> Details { get; set; }
    }
}
