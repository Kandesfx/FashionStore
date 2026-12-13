using System.Collections.Generic;

namespace FashionStore.Models.ViewModels
{
    public class CartViewModel
    {
        public int CartId { get; set; }
        public List<CartItemViewModel> Items { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalItems { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal DiscountAmount { get; set; }
        public string CouponCode { get; set; }
        public decimal GrandTotal { get; set; }

        // Thông tin khuyến mãi tự động áp dụng
        public int? AppliedPromotionId { get; set; }
        public string AppliedPromotionName { get; set; }
        public string AppliedPromotionType { get; set; }
        public string AppliedPromotionSummary { get; set; }
        public decimal PromotionDiscountAmount { get; set; }
        public decimal PromotionShippingDiscount { get; set; }
        public int PromotionFreeUnits { get; set; }
        public string PromotionHint { get; set; }
        public List<PromotionAppliedDetail> AppliedPromotions { get; set; } = new List<PromotionAppliedDetail>();
    }

    public class PromotionAppliedDetail
    {
        public int PromotionId { get; set; }
        public string Name { get; set; }
        public string PromotionType { get; set; }
        public string Summary { get; set; }
        public decimal ProductDiscountAmount { get; set; }
        public decimal ShippingDiscountAmount { get; set; }
        public int FreeUnits { get; set; }
        public string FreeItemDescription { get; set; }
    }

    public class PromotionEvaluationResult
    {
        public int? BestProductPromotionId { get; set; }
        public string BestProductPromotionName { get; set; }
        public string BestProductPromotionType { get; set; }
        public string BestProductPromotionSummary { get; set; }
        public decimal ProductDiscountAmount { get; set; }
        public int FreeUnits { get; set; }

        public int? BestShippingPromotionId { get; set; }
        public string BestShippingPromotionName { get; set; }
        public decimal ShippingDiscountAmount { get; set; }

        public decimal TotalDiscountAmount => ProductDiscountAmount + ShippingDiscountAmount;
        public string HintMessage { get; set; }
        public List<PromotionAppliedDetail> Details { get; set; } = new List<PromotionAppliedDetail>();
    }

    public class CartItemViewModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string ImageUrl { get; set; }
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public int Quantity { get; set; }
        public decimal SubTotal { get; set; }
        public int Stock { get; set; }
        
        // Variant info
        public int? ProductVariantId { get; set; }
        public string Size { get; set; }
        public string Color { get; set; }
        
        public decimal FinalPrice => DiscountPrice ?? Price;
    }
}

