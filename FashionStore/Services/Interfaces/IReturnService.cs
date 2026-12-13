using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public class ExchangeVariantOption
    {
        public int VariantId { get; set; }
        public string Size { get; set; }
        public string Color { get; set; }
        public string SKU { get; set; }
        public string Label { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
    }

    public class ExchangeProductOption
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal BasePrice { get; set; }
        public int ProductStock { get; set; }
        public bool HasVariants { get; set; }
        public List<ExchangeVariantOption> Variants { get; set; } = new List<ExchangeVariantOption>();
    }

    public class ExchangeSummaryInfo
    {
        public int? FromOrderDetailId { get; set; }
        public int? FromProductId { get; set; }
        public int? FromVariantId { get; set; }
        public string FromProductName { get; set; }
        public string FromVariantLabel { get; set; }
        public decimal FromUnitPrice { get; set; }
        public int Quantity { get; set; }

        public int? TargetProductId { get; set; }
        public int? TargetVariantId { get; set; }
        public string TargetProductName { get; set; }
        public string TargetVariantLabel { get; set; }
        public decimal TargetUnitPrice { get; set; }
        public int CurrentTargetStock { get; set; }

        public bool IsRestocked { get; set; }
        public bool IsExchangeDeducted { get; set; }
    }

    public interface IReturnService
    {
        IEnumerable<Return> GetAll(string status = null, string returnType = null);
        IEnumerable<Return> GetByUserId(int userId);
        IEnumerable<Return> GetByOrderId(int orderId);
        Return GetById(int id);
        List<ExchangeProductOption> GetExchangeCatalog(IEnumerable<int> alwaysIncludeProductIds = null);
        ExchangeSummaryInfo GetExchangeSummary(Return returnRequest);
        Return CreateReturnRequest(
            int userId,
            int orderId,
            string returnType,
            string reason,
            string description,
            string bankName = null,
            string bankAccount = null,
            string bankOwner = null,
            string exchangeRequest = null,
            int? exchangeFromOrderDetailId = null,
            int? exchangeQuantity = null,
            int? exchangeTargetProductId = null,
            int? exchangeTargetVariantId = null);
        void SubmitCustomerReturnInfo(
            int returnId,
            int userId,
            string returnCarrier,
            string returnTrackingNumber,
            string bankName,
            string bankAccount,
            string bankOwner);
        void ConfirmExchangeReceived(int returnId, int userId);
        void CancelByCustomer(int returnId, int userId);
        void UpdateReturnStatus(
            int returnId,
            string status,
            int adminUserId,
            string returnTrackingNumber,
            string notes,
            bool restockInventory,
            bool createRefund,
            string faultParty = null,
            decimal? returnShippingFee = null,
            decimal? exchangeShippingFee = null,
            bool? refundOriginalShipping = null,
            decimal? customRefundAmount = null,
            string exchangeTrackingNumber = null,
            bool deductExchangeInventory = true,
            int? exchangeFromOrderDetailId = null,
            int? exchangeQuantity = null,
            int? exchangeTargetProductId = null,
            int? exchangeTargetVariantId = null);
    }
}
