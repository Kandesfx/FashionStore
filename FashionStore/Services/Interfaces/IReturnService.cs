using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IReturnService
    {
        IEnumerable<Return> GetAll(string status = null);
        IEnumerable<Return> GetByUserId(int userId);
        IEnumerable<Return> GetByOrderId(int orderId);
        Return GetById(int id);
        Return CreateReturnRequest(int userId, int orderId, string returnType, string reason, string description);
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
            decimal? customRefundAmount = null);
    }
}
