using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using System.Text.RegularExpressions;

namespace FashionStore.Models.Entities
{
    #region Partial Extensions & Metadata Registrations

    [MetadataType(typeof(AddressMetadata))]
    public partial class Address { }

    [MetadataType(typeof(AuditLogMetadata))]
    public partial class AuditLog { }

    [MetadataType(typeof(BrandMetadata))]
    public partial class Brand { }

    [MetadataType(typeof(CategoryMetadata))]
    public partial class Category { }

    [MetadataType(typeof(CollectionMetadata))]
    public partial class Collection { }

    [MetadataType(typeof(ColorMetadata))]
    public partial class Color { }

    [MetadataType(typeof(CouponMetadata))]
    public partial class Coupon { }

    [MetadataType(typeof(MaterialMetadata))]
    public partial class Material { }

    [MetadataType(typeof(OrderMetadata))]
    public partial class Order
    {
        public string OrderCode => FashionStore.Utilities.OrderCodeHelper.FormatOrderCode(Id);
    }

    [MetadataType(typeof(ProductMetadata))]
    public partial class Product
    {
        public decimal FinalPrice => DiscountPrice ?? Price;

        [Display(Name = "Điểm đánh giá trung bình")]
        public decimal? AverageRating { get; set; }

        [Display(Name = "Tổng số đánh giá")]
        public int TotalReviews { get; set; }
    }

    [MetadataType(typeof(ProductReviewMetadata))]
    public partial class ProductReview { }

    [MetadataType(typeof(PromotionMetadata))]
    public partial class Promotion
    {
        [NotMapped]
        public int BuyQuantity
        {
            get => PromotionType == "BuyXGetY" && DiscountPercentage.HasValue && DiscountPercentage.Value >= 1
                ? (int)Math.Round(DiscountPercentage.Value)
                : 2;
            set
            {
                if (PromotionType == "BuyXGetY")
                {
                    DiscountPercentage = value;
                }
            }
        }

        [NotMapped]
        public int GetQuantity
        {
            get => PromotionType == "BuyXGetY" && DiscountAmount.HasValue && DiscountAmount.Value >= 1
                ? (int)Math.Round(DiscountAmount.Value)
                : 1;
            set
            {
                if (PromotionType == "BuyXGetY")
                {
                    DiscountAmount = value;
                }
            }
        }

        [NotMapped]
        public string PromotionSummary
        {
            get
            {
                switch (PromotionType)
                {
                    case "Percentage":
                        var pctText = DiscountPercentage.HasValue ? DiscountPercentage.Value.ToString("0.##") : "0";
                        return MaximumDiscountAmount.HasValue && MaximumDiscountAmount.Value > 0
                            ? $"Giảm {pctText}% (tối đa {MaximumDiscountAmount.Value:N0} ₫)"
                            : $"Giảm {pctText}%";
                    case "FixedAmount":
                        return $"Giảm {(DiscountAmount ?? 0):N0} ₫";
                    case "BuyXGetY":
                        return $"Mua {BuyQuantity} tặng {GetQuantity}";
                    case "FreeShipping":
                        return MaximumDiscountAmount.HasValue && MaximumDiscountAmount.Value > 0
                            ? $"Miễn phí vận chuyển (tối đa {MaximumDiscountAmount.Value:N0} ₫)"
                            : "Miễn phí vận chuyển";
                    default:
                        return PromotionType ?? "";
                }
            }
        }
    }

    [MetadataType(typeof(RefundMetadata))]
    public partial class Refund { }

    [MetadataType(typeof(ReturnMetadata))]
    public partial class Return
    {
        private static readonly Regex RmaFeeTagRegex = new Regex(@"\[RMA_FEE\|([^\]]+)\]", RegexOptions.Compiled);
        private static readonly Regex RmaCustTagRegex = new Regex(@"\[RMA_CUST\|([^\]]+)\]", RegexOptions.Compiled);

        [NotMapped]
        public string CleanNotes => StripRmaFeeMeta(Notes);

        [NotMapped]
        public string CleanDescription => StripRmaCustMeta(Description);

        [NotMapped]
        public string FaultParty => GetRmaMeta(Notes, RmaFeeTagRegex, "fault", "CustomerFault");

        [NotMapped]
        public decimal ReturnShippingFee => GetRmaDecimal("retShip", 0m);

        [NotMapped]
        public decimal ExchangeShippingFee => GetRmaDecimal("exShip", 0m);

        [NotMapped]
        public bool RefundOriginalShipping => GetRmaBool("origShip", false);

        [NotMapped]
        public decimal CalculatedRefundAmount => GetRmaDecimal("refund", 0m);

        [NotMapped]
        public string ExchangeTrackingNumber => GetRmaMeta(Notes, RmaFeeTagRegex, "exTrack", string.Empty);

        [NotMapped]
        public string CustomerBankName => GetRmaMeta(Description, RmaCustTagRegex, "bank", string.Empty);

        [NotMapped]
        public string CustomerBankAccount => GetRmaMeta(Description, RmaCustTagRegex, "acc", string.Empty);

        [NotMapped]
        public string CustomerBankOwner => GetRmaMeta(Description, RmaCustTagRegex, "owner", string.Empty);

        [NotMapped]
        public string CustomerReturnCarrier => GetRmaMeta(Description, RmaCustTagRegex, "carrier", string.Empty);

        [NotMapped]
        public string ExchangeRequestDetail => GetRmaMeta(Description, RmaCustTagRegex, "exReq", string.Empty);

        [NotMapped]
        public int? ExchangeFromOrderDetailId => GetRmaCustInt("exOd");

        [NotMapped]
        public int ExchangeQuantity => GetRmaCustInt("exQty") ?? 0;

        [NotMapped]
        public int? ExchangeTargetProductId => GetRmaCustInt("exProd");

        [NotMapped]
        public int? ExchangeTargetVariantId => GetRmaCustInt("exVar");

        [NotMapped]
        public bool HasStructuredExchange => ExchangeTargetProductId.HasValue && ExchangeQuantity > 0;

        [NotMapped]
        public bool HasRefundBankInfo => !string.IsNullOrWhiteSpace(CustomerBankName) && !string.IsNullOrWhiteSpace(CustomerBankAccount);

        [NotMapped]
        public bool HasFeeCalculated => !string.IsNullOrWhiteSpace(Notes) && RmaFeeTagRegex.IsMatch(Notes);

        [NotMapped]
        public string FaultPartyDisplay
        {
            get
            {
                switch (FaultParty)
                {
                    case "ShopFault":
                        return "Lỗi của cửa hàng";
                    case "CarrierFault":
                        return "Lỗi đơn vị vận chuyển";
                    default:
                        return "Khách hàng thay đổi ý";
                }
            }
        }

        private static string SanitizeMetaValue(string val, int maxLen = 120)
        {
            if (string.IsNullOrWhiteSpace(val)) return string.Empty;
            var s = val.Replace("|", "/").Replace("[", "(").Replace("]", ")").Replace("\r", " ").Replace("\n", " ").Trim();
            return s.Length > maxLen ? s.Substring(0, maxLen) : s;
        }

        public static string StripRmaFeeMeta(string notes)
        {
            if (string.IsNullOrWhiteSpace(notes)) return string.Empty;
            var cleaned = RmaFeeTagRegex.Replace(notes, string.Empty);
            return Regex.Replace(cleaned, @"(\r?\n){3,}", Environment.NewLine + Environment.NewLine).Trim();
        }

        public static string StripRmaCustMeta(string description)
        {
            if (string.IsNullOrWhiteSpace(description)) return string.Empty;
            var cleaned = RmaCustTagRegex.Replace(description, string.Empty);
            return Regex.Replace(cleaned, @"(\r?\n){3,}", Environment.NewLine + Environment.NewLine).Trim();
        }

        public static string BuildNotesWithFeeMeta(
            string plainNotes,
            string faultParty,
            decimal returnShippingFee,
            decimal exchangeShippingFee,
            bool refundOriginalShipping,
            decimal calculatedRefundAmount,
            string exchangeTrackingNumber = null)
        {
            var clean = StripRmaFeeMeta(plainNotes);
            var safeFault = string.IsNullOrWhiteSpace(faultParty) ? "CustomerFault" : faultParty.Trim();
            var safeExTrack = SanitizeMetaValue(exchangeTrackingNumber, 80);

            var tag = string.Format(
                CultureInfo.InvariantCulture,
                "[RMA_FEE|fault={0}|retShip={1:0.##}|exShip={2:0.##}|origShip={3}|refund={4:0.##}{5}]",
                safeFault,
                Math.Max(0m, returnShippingFee),
                Math.Max(0m, exchangeShippingFee),
                refundOriginalShipping ? "true" : "false",
                Math.Max(0m, calculatedRefundAmount),
                string.IsNullOrEmpty(safeExTrack) ? string.Empty : "|exTrack=" + safeExTrack);

            if (string.IsNullOrWhiteSpace(clean))
                return tag.Length > 500 ? tag.Substring(0, 500) : tag;

            int maxCleanLen = Math.Max(0, 495 - tag.Length);
            if (clean.Length > maxCleanLen)
                clean = clean.Substring(0, maxCleanLen).TrimEnd();

            return string.IsNullOrWhiteSpace(clean) ? tag : clean + Environment.NewLine + tag;
        }

        public static string BuildDescriptionWithCustomerMeta(
            string plainDescription,
            string bankName,
            string bankAccount,
            string bankOwner,
            string returnCarrier,
            string exchangeRequest,
            int? exchangeFromOrderDetailId = null,
            int? exchangeQuantity = null,
            int? exchangeTargetProductId = null,
            int? exchangeTargetVariantId = null)
        {
            var clean = StripRmaCustMeta(plainDescription);
            var parts = new System.Collections.Generic.List<string>();

            var sBank = SanitizeMetaValue(bankName, 80);
            var sAcc = SanitizeMetaValue(bankAccount, 50);
            var sOwner = SanitizeMetaValue(bankOwner, 80);
            var sCarrier = SanitizeMetaValue(returnCarrier, 60);
            var sExReq = SanitizeMetaValue(exchangeRequest, 180);

            if (!string.IsNullOrEmpty(sBank)) parts.Add("bank=" + sBank);
            if (!string.IsNullOrEmpty(sAcc)) parts.Add("acc=" + sAcc);
            if (!string.IsNullOrEmpty(sOwner)) parts.Add("owner=" + sOwner);
            if (!string.IsNullOrEmpty(sCarrier)) parts.Add("carrier=" + sCarrier);
            if (exchangeFromOrderDetailId.HasValue && exchangeFromOrderDetailId.Value > 0) parts.Add("exOd=" + exchangeFromOrderDetailId.Value);
            if (exchangeQuantity.HasValue && exchangeQuantity.Value > 0) parts.Add("exQty=" + exchangeQuantity.Value);
            if (exchangeTargetProductId.HasValue && exchangeTargetProductId.Value > 0) parts.Add("exProd=" + exchangeTargetProductId.Value);
            if (exchangeTargetVariantId.HasValue && exchangeTargetVariantId.Value > 0) parts.Add("exVar=" + exchangeTargetVariantId.Value);
            if (!string.IsNullOrEmpty(sExReq)) parts.Add("exReq=" + sExReq);

            if (parts.Count == 0)
                return clean.Length > 1000 ? clean.Substring(0, 1000) : clean;

            var tag = "[RMA_CUST|" + string.Join("|", parts) + "]";
            if (string.IsNullOrWhiteSpace(clean))
                return tag.Length > 1000 ? tag.Substring(0, 1000) : tag;

            int maxCleanLen = Math.Max(0, 990 - tag.Length);
            if (clean.Length > maxCleanLen)
                clean = clean.Substring(0, maxCleanLen).TrimEnd();

            return string.IsNullOrWhiteSpace(clean) ? tag : clean + Environment.NewLine + tag;
        }

        private static string GetRmaMeta(string source, Regex regex, string key, string defaultValue)
        {
            if (string.IsNullOrWhiteSpace(source)) return defaultValue;
            var matches = regex.Matches(source);
            if (matches.Count == 0) return defaultValue;
            var payload = matches[matches.Count - 1].Groups[1].Value;
            foreach (var part in payload.Split('|'))
            {
                var eq = part.IndexOf('=');
                if (eq > 0 && string.Equals(part.Substring(0, eq).Trim(), key, StringComparison.OrdinalIgnoreCase))
                {
                    return part.Substring(eq + 1).Trim();
                }
            }
            return defaultValue;
        }

        private decimal GetRmaDecimal(string key, decimal defaultValue)
        {
            var raw = GetRmaMeta(Notes, RmaFeeTagRegex, key, null);
            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var val)
                ? val
                : defaultValue;
        }

        private bool GetRmaBool(string key, bool defaultValue)
        {
            var raw = GetRmaMeta(Notes, RmaFeeTagRegex, key, null);
            return bool.TryParse(raw, out var val) ? val : defaultValue;
        }

        private int? GetRmaCustInt(string key)
        {
            var raw = GetRmaMeta(Description, RmaCustTagRegex, key, null);
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var val) && val > 0
                ? (int?)val
                : null;
        }
    }

    [MetadataType(typeof(SizeMetadata))]
    public partial class Size { }

    [MetadataType(typeof(StockReceiptMetadata))]
    public partial class StockReceipt { }

    [MetadataType(typeof(SupplierMetadata))]
    public partial class Supplier { }

    [MetadataType(typeof(UserMetadata))]
    public partial class User { }

    [MetadataType(typeof(WishlistMetadata))]
    public partial class Wishlist { }

    #endregion

    #region Metadata Buddy Classes

    public sealed class AddressMetadata
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Họ và tên người nhận")]
        public string RecipientName { get; set; }

        [Required]
        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; }

        [Required]
        [StringLength(200)]
        [Display(Name = "Địa chỉ")]
        public string StreetAddress { get; set; }

        [StringLength(100)]
        [Display(Name = "Phường/Xã")]
        public string Ward { get; set; }

        [StringLength(100)]
        [Display(Name = "Quận/Huyện")]
        public string District { get; set; }

        [StringLength(100)]
        [Display(Name = "Tỉnh/Thành phố")]
        public string Province { get; set; }

        [StringLength(20)]
        [Display(Name = "Mã bưu điện")]
        public string PostalCode { get; set; }

        [Display(Name = "Địa chỉ mặc định")]
        public bool IsDefault { get; set; }

        [StringLength(50)]
        [Display(Name = "Loại địa chỉ")]
        public string AddressType { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class AuditLogMetadata
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Bảng")]
        public string TableName { get; set; }

        [Required]
        [Display(Name = "ID bản ghi")]
        public int RecordId { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Hành động")]
        public string Action { get; set; }

        [StringLength(100)]
        [Display(Name = "Trường")]
        public string FieldName { get; set; }

        [Display(Name = "Giá trị cũ")]
        public string OldValue { get; set; }

        [Display(Name = "Giá trị mới")]
        public string NewValue { get; set; }

        [StringLength(50)]
        [Display(Name = "IP")]
        public string IpAddress { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }
    }

    public sealed class BrandMetadata
    {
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
        public int DisplayOrder { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class CategoryMetadata
    {
        [Required(ErrorMessage = "Tên danh mục là bắt buộc")]
        [StringLength(100)]
        [Display(Name = "Tên danh mục")]
        public string CategoryName { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [StringLength(255)]
        [Display(Name = "Hình ảnh")]
        public string ImageUrl { get; set; }

        [Required]
        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [StringLength(200)]
        [Display(Name = "Slug")]
        public string Slug { get; set; }

        [StringLength(200)]
        [Display(Name = "Meta Title")]
        public string MetaTitle { get; set; }

        [StringLength(500)]
        [Display(Name = "Meta Description")]
        public string MetaDescription { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class CollectionMetadata
    {
        [Required]
        [StringLength(200)]
        [Display(Name = "Tên bộ sưu tập")]
        public string Name { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [StringLength(255)]
        [Display(Name = "Hình ảnh")]
        public string ImageUrl { get; set; }

        [StringLength(200)]
        [Display(Name = "Slug")]
        public string Slug { get; set; }

        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class ColorMetadata
    {
        [Required(ErrorMessage = "Tên màu là bắt buộc")]
        [StringLength(50)]
        [Display(Name = "Tên màu")]
        public string ColorName { get; set; }

        [StringLength(20)]
        [Display(Name = "Mã màu Hex")]
        public string HexCode { get; set; }

        [Required]
        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }
    }

    public sealed class CouponMetadata
    {
        [Required]
        [StringLength(50)]
        [Display(Name = "Mã giảm giá")]
        public string Code { get; set; }

        [StringLength(200)]
        [Display(Name = "Tên")]
        public string Name { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Loại")]
        public string DiscountType { get; set; }

        [Range(0, 100)]
        [Display(Name = "Phần trăm giảm")]
        public decimal? DiscountPercentage { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Số tiền giảm")]
        public decimal? DiscountAmount { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giá trị đơn tối thiểu")]
        public decimal? MinimumOrderAmount { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giá trị giảm tối đa")]
        public decimal? MaximumDiscountAmount { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày kết thúc")]
        public DateTime EndDate { get; set; }

        [Display(Name = "Giới hạn số lượt")]
        public int? UsageLimit { get; set; }

        [Display(Name = "Số lượt đã dùng")]
        public int UsedCount { get; set; }

        [Display(Name = "Giới hạn lượt mỗi khách")]
        public int? UsageLimitPerUser { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class MaterialMetadata
    {
        [Required(ErrorMessage = "Tên chất liệu là bắt buộc")]
        [StringLength(100)]
        [Display(Name = "Tên chất liệu")]
        public string MaterialName { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime CreatedDate { get; set; }
    }

    public sealed class OrderMetadata
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày đặt hàng")]
        public DateTime OrderDate { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [DataType(DataType.Currency)]
        [Display(Name = "Tổng tiền")]
        public decimal TotalAmount { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Địa chỉ giao hàng")]
        public string ShippingAddress { get; set; }

        [StringLength(50)]
        [Display(Name = "Phương thức thanh toán")]
        public string PaymentMethod { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [StringLength(20)]
        [Display(Name = "Số điện thoại người nhận")]
        public string RecipientPhone { get; set; }

        [StringLength(100)]
        [Display(Name = "Tên người nhận")]
        public string RecipientName { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày duyệt")]
        public DateTime? ApprovedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày đóng gói")]
        public DateTime? PackedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày giao hàng")]
        public DateTime? ShippedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày hoàn thành")]
        public DateTime? CompletedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày hủy")]
        public DateTime? CancelledDate { get; set; }

        [StringLength(500)]
        [Display(Name = "Lý do hủy")]
        public string CancellationReason { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Phí vận chuyển")]
        public decimal ShippingFee { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giảm giá")]
        public decimal DiscountAmount { get; set; }

        [StringLength(50)]
        [Display(Name = "Mã giảm giá")]
        public string CouponCode { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class ProductMetadata
    {
        [Required(ErrorMessage = "Tên sản phẩm là bắt buộc")]
        [StringLength(200)]
        [Display(Name = "Tên sản phẩm")]
        public string ProductName { get; set; }

        [Display(Name = "Mô tả")]
        [DataType(DataType.MultilineText)]
        public string Description { get; set; }

        [Required(ErrorMessage = "Giá là bắt buộc")]
        [Range(0, double.MaxValue, ErrorMessage = "Giá phải lớn hơn 0")]
        [DataType(DataType.Currency)]
        [Display(Name = "Giá")]
        public decimal Price { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "Giá khuyến mãi phải lớn hơn 0")]
        [DataType(DataType.Currency)]
        [Display(Name = "Giá khuyến mãi")]
        public decimal? DiscountPrice { get; set; }

        [Required]
        [Display(Name = "Danh mục")]
        public int CategoryId { get; set; }

        [Display(Name = "Thương hiệu")]
        public int? BrandId { get; set; }

        [Display(Name = "Chất liệu")]
        public int? MaterialId { get; set; }

        [StringLength(30)]
        [Display(Name = "Giới tính")]
        public string TargetGender { get; set; }

        [StringLength(50)]
        [Display(Name = "Mùa / Phong cách")]
        public string Season { get; set; }

        [StringLength(255)]
        [Display(Name = "Hình ảnh")]
        public string ImageUrl { get; set; }

        [StringLength(255)]
        [Display(Name = "Hình ảnh chi tiết 1")]
        public string Detail1 { get; set; }

        [StringLength(255)]
        [Display(Name = "Hình ảnh chi tiết 2")]
        public string Detail2 { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn kho phải >= 0")]
        [Display(Name = "Tồn kho")]
        public int Stock { get; set; }

        [Required]
        [Display(Name = "Sản phẩm nổi bật")]
        public bool Featured { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [StringLength(200)]
        [Display(Name = "Slug")]
        public string Slug { get; set; }

        [StringLength(200)]
        [Display(Name = "Meta Title")]
        public string MetaTitle { get; set; }

        [StringLength(500)]
        [Display(Name = "Meta Description")]
        public string MetaDescription { get; set; }

        [StringLength(50)]
        [Display(Name = "SKU")]
        public string SKU { get; set; }

        [StringLength(50)]
        [Display(Name = "Barcode")]
        public string Barcode { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giá vốn")]
        public decimal? CostPrice { get; set; }

        [Range(0, int.MaxValue)]
        [Display(Name = "Cảnh báo tồn thấp")]
        public int LowStockThreshold { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class ProductReviewMetadata
    {
        [Required]
        public int ProductId { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        [Range(1, 5)]
        [Display(Name = "Điểm đánh giá")]
        public int Rating { get; set; }

        [StringLength(200)]
        [Display(Name = "Tiêu đề")]
        public string Title { get; set; }

        [StringLength(2000)]
        [Display(Name = "Nội dung đánh giá")]
        public string ReviewText { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; }

        [Display(Name = "Đã mua hàng")]
        public bool IsVerifiedPurchase { get; set; }

        [Display(Name = "Số lượt hữu ích")]
        public int HelpfulCount { get; set; }

        [Display(Name = "Số lượt không hữu ích")]
        public int NotHelpfulCount { get; set; }

        [Display(Name = "Số lượt báo cáo")]
        public int ReportCount { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú admin")]
        public string AdminNotes { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày duyệt")]
        public DateTime? ReviewedDate { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class PromotionMetadata
    {
        [Required]
        [StringLength(200)]
        [Display(Name = "Tên khuyến mãi")]
        public string Name { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string Description { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Loại")]
        public string PromotionType { get; set; }

        [Range(0, 100)]
        [Display(Name = "Phần trăm giảm")]
        public decimal? DiscountPercentage { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Số tiền giảm")]
        public decimal? DiscountAmount { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giá trị đơn tối thiểu")]
        public decimal? MinimumOrderAmount { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "Giá trị giảm tối đa")]
        public decimal? MaximumDiscountAmount { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày kết thúc")]
        public DateTime EndDate { get; set; }

        [Display(Name = "Giới hạn số lượt")]
        public int? UsageLimit { get; set; }

        [Display(Name = "Số lượt đã dùng")]
        public int UsedCount { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class RefundMetadata
    {
        [Required]
        public int OrderId { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Số tiền hoàn")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Loại hoàn")]
        public string RefundType { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; }

        [StringLength(500)]
        [Display(Name = "Lý do")]
        public string Reason { get; set; }

        [StringLength(100)]
        [Display(Name = "Mã giao dịch hoàn")]
        public string RefundTransactionId { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày hoàn thành")]
        public DateTime? CompletedDate { get; set; }
    }

    public sealed class ReturnMetadata
    {
        [Required]
        public int OrderId { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Loại yêu cầu")]
        public string ReturnType { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; }

        [Required]
        [StringLength(500)]
        [Display(Name = "Lý do")]
        public string Reason { get; set; }

        [StringLength(1000)]
        [Display(Name = "Mô tả chi tiết")]
        public string Description { get; set; }

        [StringLength(100)]
        [Display(Name = "Mã vận đơn hoàn")]
        public string ReturnTrackingNumber { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày yêu cầu")]
        public DateTime RequestedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày duyệt")]
        public DateTime? ApprovedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày nhận hàng")]
        public DateTime? ReceivedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày hoàn thành")]
        public DateTime? CompletedDate { get; set; }
    }

    public sealed class SizeMetadata
    {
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
        public string SizeGroup { get; set; }

        [Required]
        [Display(Name = "Thứ tự hiển thị")]
        public int DisplayOrder { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }
    }

    public sealed class StockReceiptMetadata
    {
        [Required]
        [StringLength(50)]
        [Display(Name = "Mã phiếu nhập")]
        public string ReceiptCode { get; set; }

        [Required]
        [Display(Name = "Nhà cung cấp")]
        public int SupplierId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày nhập")]
        public DateTime ReceiptDate { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        [Display(Name = "Tổng giá trị nhập")]
        public decimal TotalAmount { get; set; }

        [Required]
        [StringLength(30)]
        [Display(Name = "Trạng thái")]
        public string Status { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class SupplierMetadata
    {
        [Required(ErrorMessage = "Mã nhà cung cấp là bắt buộc")]
        [StringLength(50)]
        [Display(Name = "Mã NCC")]
        public string SupplierCode { get; set; }

        [Required(ErrorMessage = "Tên nhà cung cấp là bắt buộc")]
        [StringLength(200)]
        [Display(Name = "Tên nhà cung cấp")]
        public string SupplierName { get; set; }

        [StringLength(100)]
        [Display(Name = "Người liên hệ")]
        public string ContactName { get; set; }

        [StringLength(20)]
        [Display(Name = "Số điện thoại")]
        public string Phone { get; set; }

        [StringLength(100)]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [StringLength(300)]
        [Display(Name = "Địa chỉ")]
        public string Address { get; set; }

        [StringLength(50)]
        [Display(Name = "Mã số thuế")]
        public string TaxCode { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú")]
        public string Notes { get; set; }

        [Required]
        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày tạo")]
        public DateTime CreatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }
    }

    public sealed class UserMetadata
    {
        [Required(ErrorMessage = "Tên đăng nhập là bắt buộc")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "Tên đăng nhập phải từ 3-50 ký tự")]
        public string Username { get; set; }

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [StringLength(100)]
        public string Email { get; set; }

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; }

        [StringLength(100)]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; }

        [StringLength(20)]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string Phone { get; set; }

        [StringLength(255)]
        public string Address { get; set; }

        [Required]
        public int RoleId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime CreatedDate { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [StringLength(50)]
        [Display(Name = "Giới tính")]
        public string Gender { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Ngày sinh")]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(100)]
        [Display(Name = "Kênh chuyển đổi")]
        public string ConversionChannel { get; set; }

        [Display(Name = "Tổng giá trị đơn hàng")]
        public decimal TotalOrderValue { get; set; }

        [Display(Name = "Số đơn hàng")]
        public int TotalOrders { get; set; }

        [StringLength(500)]
        [Display(Name = "Ghi chú nội bộ")]
        public string InternalNotes { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày cập nhật")]
        public DateTime? UpdatedDate { get; set; }

        [DataType(DataType.DateTime)]
        [Display(Name = "Lần đăng nhập cuối")]
        public DateTime? LastLoginDate { get; set; }
    }

    public sealed class WishlistMetadata
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        public int ProductId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        [Display(Name = "Ngày thêm")]
        public DateTime CreatedDate { get; set; }
    }

    #endregion
}
