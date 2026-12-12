using System.ComponentModel.DataAnnotations;

namespace FashionStore.Models.ViewModels
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Họ tên người nhận là bắt buộc")]
        [StringLength(100)]
        [Display(Name = "Họ tên người nhận")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Số điện thoại là bắt buộc")]
        [StringLength(20)]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; }

        [Display(Name = "Tỉnh/Thành phố ID")]
        public int? ProvinceId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Tỉnh/Thành phố")]
        [StringLength(100)]
        [Display(Name = "Tỉnh/Thành phố")]
        public string ProvinceName { get; set; }

        [Display(Name = "Quận/Huyện ID")]
        public int? DistrictId { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Quận/Huyện")]
        [StringLength(100)]
        [Display(Name = "Quận/Huyện")]
        public string DistrictName { get; set; }

        [StringLength(50)]
        [Display(Name = "Phường/Xã Code")]
        public string WardCode { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn Phường/Xã")]
        [StringLength(100)]
        [Display(Name = "Phường/Xã")]
        public string WardName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập số nhà, tên đường")]
        [StringLength(250)]
        [Display(Name = "Số nhà, tên đường")]
        public string StreetAddress { get; set; }

        [StringLength(500)]
        [Display(Name = "Địa chỉ giao hàng")]
        public string ShippingAddress { get; set; }

        [StringLength(30)]
        [Display(Name = "Gói giao hàng")]
        public string DeliveryMode { get; set; } = "standard";

        [StringLength(50)]
        [Display(Name = "Phương thức thanh toán")]
        public string PaymentMethod { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }
    }
}

