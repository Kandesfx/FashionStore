using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IRefundService
    {
        IEnumerable<Refund> GetAll(string status = null);
        IEnumerable<Refund> GetByOrderId(int orderId);
        Refund GetById(int id);
        Refund CreateRefund(int orderId, decimal amount, string refundType, string reason, string refundTransactionId, string notes, int adminUserId);
        void UpdateRefundStatus(int refundId, string status, string refundTransactionId, string notes, int adminUserId);
    }
}
