using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class RefundService : IRefundService
    {
        private readonly IUnitOfWork _unitOfWork;

        public RefundService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Refund> GetAll(string status = null)
        {
            var list = _unitOfWork.Refunds.GetAllWithDetails();
            if (!string.IsNullOrWhiteSpace(status))
            {
                list = list.Where(r => string.Equals(r.Status, status.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            return list.ToList();
        }

        public IEnumerable<Refund> GetByOrderId(int orderId)
        {
            return _unitOfWork.Refunds.GetByOrderId(orderId);
        }

        public Refund GetById(int id)
        {
            return _unitOfWork.Refunds.GetById(id);
        }

        public Refund CreateRefund(int orderId, decimal amount, string refundType, string reason, string refundTransactionId, string notes, int adminUserId)
        {
            var order = _unitOfWork.Orders.GetById(orderId);
            if (order == null)
                throw new InvalidOperationException("Đơn hàng không tồn tại.");

            if (amount <= 0 || amount > order.TotalAmount)
                throw new ArgumentException($"Số tiền hoàn phải lớn hơn 0 và không vượt quá tổng đơn hàng ({order.TotalAmount:N0} đ).");

            var payment = _unitOfWork.Payments.GetByOrderId(orderId)
                .FirstOrDefault(p => string.Equals(p.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                ?? _unitOfWork.Payments.GetByOrderId(orderId).FirstOrDefault();

            var refund = new Refund
            {
                OrderId = orderId,
                PaymentId = payment?.Id,
                Amount = amount,
                RefundType = string.Equals(refundType, "Partial", StringComparison.OrdinalIgnoreCase) ? "Partial" : "Full",
                Status = "Pending",
                Reason = reason?.Trim(),
                RefundTransactionId = refundTransactionId?.Trim(),
                Notes = notes?.Trim(),
                ProcessedByUserId = adminUserId,
                CreatedDate = DateTime.Now
            };

            _unitOfWork.Refunds.Add(refund);
            _unitOfWork.Complete();
            return refund;
        }

        public void UpdateRefundStatus(int refundId, string status, string refundTransactionId, string notes, int adminUserId)
        {
            var validStatuses = new[] { "Pending", "Approved", "Completed", "Rejected" };
            var normalizedStatus = string.IsNullOrWhiteSpace(status) ? "" : status.Trim();
            if (!validStatuses.Contains(normalizedStatus))
                throw new ArgumentException("Trạng thái hoàn tiền không hợp lệ.");

            var refund = _unitOfWork.Refunds.GetById(refundId);
            if (refund == null)
                throw new InvalidOperationException("Bản ghi hoàn tiền không tồn tại.");

            refund.Status = normalizedStatus;
            refund.ProcessedByUserId = adminUserId;
            if (!string.IsNullOrWhiteSpace(refundTransactionId))
                refund.RefundTransactionId = refundTransactionId.Trim();
            if (notes != null)
                refund.Notes = notes.Trim();

            if (normalizedStatus == "Completed" && !refund.CompletedDate.HasValue)
            {
                refund.CompletedDate = DateTime.Now;
                if (refund.PaymentId.HasValue && string.Equals(refund.RefundType, "Full", StringComparison.OrdinalIgnoreCase))
                {
                    var payment = _unitOfWork.Payments.GetById(refund.PaymentId.Value);
                    if (payment != null)
                    {
                        payment.Status = "Refunded";
                        payment.UpdatedDate = DateTime.Now;
                        _unitOfWork.Payments.Update(payment);
                    }
                }
            }

            _unitOfWork.Refunds.Update(refund);
            _unitOfWork.Complete();
        }
    }
}
