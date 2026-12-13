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

            var existingNonRejected = _unitOfWork.Refunds.GetByOrderId(orderId)
                .Where(r => !string.Equals(r.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
                .Sum(r => r.Amount);

            var remainingRefundable = Math.Max(0m, order.TotalAmount - existingNonRejected);
            if (amount > remainingRefundable)
                throw new InvalidOperationException($"Tổng tiền hoàn sẽ vượt quá giá trị đơn hàng. Số tiền tối đa còn có thể hoàn là {remainingRefundable:N0} đ.");

            var payments = _unitOfWork.Payments.GetByOrderId(orderId).ToList();
            var payment = payments.FirstOrDefault(p =>
                string.Equals(p.Status, "Paid", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.Status, "Completed", StringComparison.OrdinalIgnoreCase));

            bool isPaidCod = string.Equals(order.PaymentMethod, "COD", StringComparison.OrdinalIgnoreCase) &&
                (string.Equals(order.Status, "Delivered", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase));

            if (payment == null && !isPaidCod)
                throw new InvalidOperationException("Đơn hàng chưa được thanh toán thành công nên không thể tạo phiếu hoàn tiền.");

            var normalizedType = (amount >= order.TotalAmount && string.Equals(refundType, "Full", StringComparison.OrdinalIgnoreCase))
                ? "Full"
                : (string.Equals(refundType, "Partial", StringComparison.OrdinalIgnoreCase) || amount < order.TotalAmount ? "Partial" : "Full");

            var refund = new Refund
            {
                OrderId = orderId,
                PaymentId = payment?.Id,
                Amount = amount,
                RefundType = normalizedType,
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

        private static bool IsAllowedRefundTransition(string currentStatus, string nextStatus)
        {
            if (string.Equals(currentStatus, nextStatus, StringComparison.OrdinalIgnoreCase))
            {
                return !string.Equals(currentStatus, "Completed", StringComparison.OrdinalIgnoreCase) &&
                       !string.Equals(currentStatus, "Rejected", StringComparison.OrdinalIgnoreCase);
            }

            switch (currentStatus)
            {
                case "Pending":
                    return nextStatus == "Approved" || nextStatus == "Completed" || nextStatus == "Rejected";
                case "Approved":
                    return nextStatus == "Completed" || nextStatus == "Rejected";
                case "Completed":
                case "Rejected":
                    return false;
                default:
                    return false;
            }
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

            if (!IsAllowedRefundTransition(refund.Status, normalizedStatus))
                throw new InvalidOperationException($"Không thể chuyển trạng thái hoàn tiền từ '{refund.Status}' sang '{normalizedStatus}'.");

            using (var tx = _unitOfWork.BeginTransaction())
            {
                refund.Status = normalizedStatus;
                refund.ProcessedByUserId = adminUserId;
                if (!string.IsNullOrWhiteSpace(refundTransactionId))
                    refund.RefundTransactionId = refundTransactionId.Trim();
                if (notes != null)
                    refund.Notes = notes.Trim();

                if (normalizedStatus == "Completed" && !refund.CompletedDate.HasValue)
                {
                    refund.CompletedDate = DateTime.Now;
                    if (refund.PaymentId.HasValue)
                    {
                        var payment = _unitOfWork.Payments.GetById(refund.PaymentId.Value);
                        if (payment != null)
                        {
                            var completedSum = _unitOfWork.Refunds.GetByOrderId(refund.OrderId)
                                .Where(r => r.Id != refund.Id && string.Equals(r.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                                .Sum(r => r.Amount) + refund.Amount;

                            if (string.Equals(refund.RefundType, "Full", StringComparison.OrdinalIgnoreCase) || completedSum >= payment.Amount)
                            {
                                payment.Status = "Refunded";
                                payment.UpdatedDate = DateTime.Now;
                                _unitOfWork.Payments.Update(payment);
                            }
                        }
                    }

                    // Khép kín quy trình RMA: khi đã chuyển khoản hoàn tiền xong thì đánh dấu yêu cầu Trả hàng hoàn tất
                    var openReturnRmas = _unitOfWork.Returns.GetByOrderId(refund.OrderId)
                        .Where(r => string.Equals(r.ReturnType, "Return", StringComparison.OrdinalIgnoreCase) &&
                                    string.Equals(r.Status, "Received", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    foreach (var rma in openReturnRmas)
                    {
                        rma.Status = "Completed";
                        if (!rma.CompletedDate.HasValue)
                            rma.CompletedDate = DateTime.Now;
                        _unitOfWork.Returns.Update(rma);
                    }
                }

                _unitOfWork.Refunds.Update(refund);
                _unitOfWork.Complete();
                tx.Commit();
            }
        }
    }
}
