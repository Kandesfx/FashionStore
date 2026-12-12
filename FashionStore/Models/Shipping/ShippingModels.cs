using System;

namespace FashionStore.Models.Shipping
{
    public class LocationOption
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
    }

    public class ShippingFeeRequest
    {
        public int? ToProvinceId { get; set; }
        public string ToProvinceName { get; set; }
        public int? ToDistrictId { get; set; }
        public string ToDistrictName { get; set; }
        public string ToWardCode { get; set; }
        public string ToWardName { get; set; }
        public string DeliveryMode { get; set; } = "standard";
        public int TotalQuantity { get; set; }
        public int WeightGrams { get; set; }
        public decimal OrderSubtotal { get; set; }
    }

    public class ShippingFeeResult
    {
        public decimal Fee { get; set; }
        public int WeightGrams { get; set; }
        public string Provider { get; set; }
        public string ServiceName { get; set; }
        public string EstimatedDeliveryText { get; set; }
        public DateTime? ExpectedDeliveryDate { get; set; }
        public bool IsFallback { get; set; }
        public string Note { get; set; }
    }

    public class ShippingProviderStatus
    {
        public bool IsGhnConfigured { get; set; }
        public string DataSource { get; set; }
        public string OriginLabel { get; set; }
    }
}
