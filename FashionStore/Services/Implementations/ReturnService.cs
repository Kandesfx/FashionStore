using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class ReturnService : IReturnService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ReturnService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Return> GetAll(string status = null)
        {
            var list = _unitOfWork.Returns.GetAllWithDetails();
            if (!string.IsNullOrWhiteSpace(status))
            {
                list = list.Where(r => string.Equals(r.Status, status.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            return list.ToList();
        }

        public IEnumerable<Return> GetByUserId(int userId)
        {
            return _unitOfWork.Returns.GetByUserId(userId);
        }

        public IEnumerable<Return> GetByOrderId(int orderId)
        {
            return _unitOfWork.Returns.GetByOrderId(orderId);
        }

        public Return GetById(int id)
        {
            return _unitOfWork.Returns.GetWithDetails(id);
        }

        public Return CreateReturnRequest(int userId, int orderId, string returnType, string reason, string description)
        {
            var order = _unitOfWork.Orders.GetById(orderId);
            if (order == null || order.UserId != userId)
                throw new InvalidOperationException("Không tìm thấy đơn hàng hoặc bạn không có quyền yêu cầu đổi/trả đơn này.");

            if (!string.Equals(order.Status, "Delivered", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Chỉ có thể yêu cầu đổi/trả cho đơn hàng đã giao thành công.");
            }

            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Vui lòng nhập lý do đổi/trả hàng.");

            var normalizedType = string.Equals(returnType, "Exchange", StringComparison.OrdinalIgnoreCase)
                ? "Exchange"
                : "Return";

            var hasOpenReturn = _unitOfWork.Returns.GetByOrderId(orderId)
                .Any(r => !string.Equals(r.Status, "Rejected", StringComparison.OrdinalIgnoreCase));
            if (hasOpenReturn)
                throw new InvalidOperationException("Đơn hàng này đã có yêu cầu đổi/trả đang được xử lý hoặc đã hoàn tất.");

            var entity = new Return
            {
                OrderId = orderId,
                ReturnType = normalizedType,
                Status = "Requested",
                Reason = reason.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                RequestedDate = DateTime.Now
            };

            _unitOfWork.Returns.Add(entity);
            _unitOfWork.Complete();
            return entity;
        }

        public void UpdateReturnStatus(int returnId, string status, int adminUserId, string returnTrackingNumber, string notes, bool restockInventory, bool createRefund)
        {
            var validStatuses = new[] { "Requested", "Approved", "Rejected", "Received", "Completed" };
            var normalizedStatus = string.IsNullOrWhiteSpace(status) ? "" : status.Trim();
            if (!validStatuses.Contains(normalizedStatus))
                throw new ArgumentException("Trạng thái đổi/trả không hợp lệ.");

            var returnRequest = _unitOfWork.Returns.GetWithDetails(returnId);
            if (returnRequest == null)
                throw new InvalidOperationException("Yêu cầu đổi/trả không tồn tại.");

            var now = DateTime.Now;
            using (var tx = _unitOfWork.BeginTransaction())
            {
                returnRequest.Status = normalizedStatus;
                returnRequest.ProcessedByUserId = adminUserId;
                if (!string.IsNullOrWhiteSpace(returnTrackingNumber))
                    returnRequest.ReturnTrackingNumber = returnTrackingNumber.Trim();
                if (notes != null)
                    returnRequest.Notes = notes.Trim();

                if (normalizedStatus == "Approved" && !returnRequest.ApprovedDate.HasValue)
                    returnRequest.ApprovedDate = now;
                if (normalizedStatus == "Received" && !returnRequest.ReceivedDate.HasValue)
                    returnRequest.ReceivedDate = now;
                if (normalizedStatus == "Completed" && !returnRequest.CompletedDate.HasValue)
                    returnRequest.CompletedDate = now;

                _unitOfWork.Returns.Update(returnRequest);

                // Hoàn tồn kho idempotent theo ReferenceCode = RMA-{returnId}
                if (restockInventory && (normalizedStatus == "Received" || normalizedStatus == "Completed"))
                {
                    var refCode = $"RMA-{returnRequest.Id}";
                    var alreadyRestocked = _unitOfWork.InventoryTransactions.Exists(
                        it => it.ReferenceCode == refCode && it.TransactionType == "Return");

                    if (!alreadyRestocked && returnRequest.Order?.OrderDetails != null)
                    {
                        foreach (var detail in returnRequest.Order.OrderDetails)
                        {
                            var product = _unitOfWork.Products.GetById(detail.ProductId);
                            if (product != null)
                            {
                                product.Stock += detail.Quantity;
                                _unitOfWork.Products.Update(product);
                            }

                            if (detail.ProductVariantId.HasValue)
                            {
                                var variant = _unitOfWork.ProductVariants.GetById(detail.ProductVariantId.Value);
                                if (variant != null)
                                {
                                    variant.Stock += detail.Quantity;
                                    _unitOfWork.ProductVariants.Update(variant);
                                }
                            }

                            _unitOfWork.InventoryTransactions.Add(new InventoryTransaction
                            {
                                ProductId = detail.ProductId,
                                ProductVariantId = detail.ProductVariantId,
                                OrderId = returnRequest.OrderId,
                                UnitCost = detail.CostPrice ?? product?.CostPrice,
                                TransactionType = "Return",
                                Quantity = detail.Quantity,
                                ReferenceCode = refCode,
                                Notes = $"Hoàn kho từ yêu cầu đổi/trả #{returnRequest.Id} (Đơn #{returnRequest.OrderId})",
                                CreatedByUserId = adminUserId,
                                CreatedDate = now
                            });
                        }
                    }
                }

                // Tạo bản ghi hoàn tiền nếu là trả hàng hoàn tiền và được yêu cầu
                if (createRefund &&
                    string.Equals(returnRequest.ReturnType, "Return", StringComparison.OrdinalIgnoreCase) &&
                    (normalizedStatus == "Approved" || normalizedStatus == "Received" || normalizedStatus == "Completed"))
                {
                    var existingRefund = _unitOfWork.Refunds.GetByOrderId(returnRequest.OrderId)
                        .FirstOrDefault(rf => !string.Equals(rf.Status, "Rejected", StringComparison.OrdinalIgnoreCase));

                    if (existingRefund == null && returnRequest.Order != null)
                    {
                        var completedPayment = _unitOfWork.Payments.GetByOrderId(returnRequest.OrderId)
                            .FirstOrDefault(p => string.Equals(p.Status, "Completed", StringComparison.OrdinalIgnoreCase));

                        _unitOfWork.Refunds.Add(new Refund
                        {
                            OrderId = returnRequest.OrderId,
                            PaymentId = completedPayment?.Id,
                            Amount = returnRequest.Order.TotalAmount,
                            RefundType = "Full",
                            Status = "Pending",
                            Reason = $"Hoàn tiền theo RMA #{returnRequest.Id}: {returnRequest.Reason}",
                            ProcessedByUserId = adminUserId,
                            CreatedDate = now
                        });
                    }
                }

                _unitOfWork.Complete();
                tx.Commit();
            }
        }
    }
}
