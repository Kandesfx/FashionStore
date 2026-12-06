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

