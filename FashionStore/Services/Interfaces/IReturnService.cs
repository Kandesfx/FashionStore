using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IReturnService
    {
        IEnumerable<Return> GetAll(string status = null, string returnType = null);
        IEnumerable<Return> GetByUserId(int userId);
        IEnumerable<Return> GetByOrderId(int orderId);
        Return GetById(int id);
        Return CreateReturnRequest(
            int userId,
            int orderId,
            string returnType,
            string reason,
            string description,
            string bankName = null,
            string bankAccount = null,
            string bankOwner = null,
            string exchangeRequest = null);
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
            string exchangeTrackingNumber = null);
    }
}
