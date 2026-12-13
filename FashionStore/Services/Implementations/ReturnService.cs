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

        private static bool IsAllowedReturnTransition(string currentStatus, string nextStatus)
        {
            if (string.Equals(currentStatus, nextStatus, StringComparison.OrdinalIgnoreCase))
            {
                return !string.Equals(currentStatus, "Completed", StringComparison.OrdinalIgnoreCase) &&
                       !string.Equals(currentStatus, "Rejected", StringComparison.OrdinalIgnoreCase);
            }

            switch (currentStatus)
            {
                case "Requested":
                    return nextStatus == "Approved" || nextStatus == "Rejected";
                case "Approved":
                    return nextStatus == "Received" || nextStatus == "Rejected";
                case "Received":
                    return nextStatus == "Completed" || nextStatus == "Rejected";
                case "Completed":
                case "Rejected":
                    return false;
                default:
                    return false;
            }
        }

        public void UpdateReturnStatus(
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
            decimal? customRefundAmount = null)
        {
            var validStatuses = new[] { "Requested", "Approved", "Rejected", "Received", "Completed" };
            var normalizedStatus = string.IsNullOrWhiteSpace(status) ? "" : status.Trim();
            if (!validStatuses.Contains(normalizedStatus))
                throw new ArgumentException("Trạng thái đổi/trả không hợp lệ.");

            var returnRequest = _unitOfWork.Returns.GetWithDetails(returnId);
            if (returnRequest == null)
                throw new InvalidOperationException("Yêu cầu đổi/trả không tồn tại.");

            if (!IsAllowedReturnTransition(returnRequest.Status, normalizedStatus))
                throw new InvalidOperationException($"Không thể chuyển trạng thái RMA từ '{returnRequest.Status}' sang '{normalizedStatus}'. Vui lòng xử lý tuần tự (Yêu cầu mới → Đã duyệt → Đã nhận hàng hoàn → Hoàn tất).");

            var order = returnRequest.Order ?? _unitOfWork.Orders.GetById(returnRequest.OrderId);
            if (order == null)
                throw new InvalidOperationException("Không tìm thấy đơn hàng liên quan.");

            var safeFaultParty = !string.IsNullOrWhiteSpace(faultParty)
                ? faultParty.Trim()
                : returnRequest.FaultParty;
            if (safeFaultParty != "ShopFault" && safeFaultParty != "CarrierFault" && safeFaultParty != "CustomerFault")
                safeFaultParty = "CustomerFault";

            decimal originalShipping = Math.Max(0m, order.ShippingFee);
            decimal productPaidSubtotal = Math.Max(0m, order.TotalAmount - originalShipping);
            decimal defaultReturnShip = originalShipping > 0 ? originalShipping : 30000m;
            bool isShopOrCarrierFault = safeFaultParty == "ShopFault" || safeFaultParty == "CarrierFault";
            bool isExchange = string.Equals(returnRequest.ReturnType, "Exchange", StringComparison.OrdinalIgnoreCase);

            decimal effReturnShip = returnShippingFee.HasValue
                ? Math.Max(0m, returnShippingFee.Value)
                : (isShopOrCarrierFault ? 0m : defaultReturnShip);

            decimal effExchangeShip = isExchange
                ? (exchangeShippingFee.HasValue
                    ? Math.Max(0m, exchangeShippingFee.Value)
                    : (isShopOrCarrierFault ? 0m : defaultReturnShip))
                : 0m;

            bool effRefundOrigShip = !isExchange && (refundOriginalShipping ?? isShopOrCarrierFault);

            decimal computedRefund = 0m;
            if (!isExchange && normalizedStatus != "Rejected")
            {
                decimal grossRefund = productPaidSubtotal + (effRefundOrigShip ? originalShipping : 0m);
                decimal suggestedRefund = Math.Max(0m, grossRefund - effReturnShip);
                if (customRefundAmount.HasValue)
                {
                    if (customRefundAmount.Value < 0m || customRefundAmount.Value > order.TotalAmount)
                        throw new ArgumentException($"Số tiền hoàn dự kiến phải từ 0 đến tổng thanh toán đơn hàng ({order.TotalAmount:N0} đ).");
                    computedRefund = customRefundAmount.Value;
                }
                else
                {
                    computedRefund = Math.Min(order.TotalAmount, suggestedRefund);
                }
            }

            var plainNotes = notes != null ? notes.Trim() : returnRequest.CleanNotes;
            var now = DateTime.Now;

            using (var tx = _unitOfWork.BeginTransaction())
            {
                returnRequest.Status = normalizedStatus;
                returnRequest.ProcessedByUserId = adminUserId;
                if (!string.IsNullOrWhiteSpace(returnTrackingNumber))
                    returnRequest.ReturnTrackingNumber = returnTrackingNumber.Trim();

                returnRequest.Notes = Return.BuildNotesWithFeeMeta(
                    plainNotes,
                    safeFaultParty,
                    effReturnShip,
                    effExchangeShip,
                    effRefundOrigShip,
                    computedRefund);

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

                // Tạo hoặc đồng bộ phiếu hoàn tiền chỉ khi ĐÃ NHẬN HÀNG HOÀN hoặc HOÀN TẤT
                if (createRefund &&
                    !isExchange &&
                    (normalizedStatus == "Received" || normalizedStatus == "Completed") &&
                    computedRefund > 0)
                {
                    var orderRefunds = _unitOfWork.Refunds.GetByOrderId(returnRequest.OrderId).ToList();
                    var activeRefund = orderRefunds.FirstOrDefault(rf => !string.Equals(rf.Status, "Rejected", StringComparison.OrdinalIgnoreCase));

                    var payments = _unitOfWork.Payments.GetByOrderId(returnRequest.OrderId).ToList();
                    var paidPayment = payments.FirstOrDefault(p =>
                        string.Equals(p.Status, "Paid", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(p.Status, "Completed", StringComparison.OrdinalIgnoreCase));

                    bool isPaidCod = string.Equals(order.PaymentMethod, "COD", StringComparison.OrdinalIgnoreCase) &&
                        (string.Equals(order.Status, "Delivered", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase));

                    if (paidPayment == null && !isPaidCod)
                    {
                        throw new InvalidOperationException("Đơn hàng chưa ghi nhận thanh toán thành công nên không thể tạo phiếu hoàn tiền.");
                    }

                    var breakdownNote =
                        $"Tiền hàng: {productPaidSubtotal:N0} đ" +
                        (effRefundOrigShip ? $" + Ship gốc: {originalShipping:N0} đ" : $" (Không hoàn ship gốc {originalShipping:N0} đ)") +
                        (effReturnShip > 0 ? $" - Phí trả hàng ({returnRequest.FaultPartyDisplay}): {effReturnShip:N0} đ" : $" (Shop chịu phí trả hàng - {returnRequest.FaultPartyDisplay})") +
                        $" => Hoàn: {computedRefund:N0} đ";

                    var refundType = computedRefund >= order.TotalAmount ? "Full" : "Partial";

                    if (activeRefund == null)
                    {
                        _unitOfWork.Refunds.Add(new Refund
                        {
                            OrderId = returnRequest.OrderId,
                            PaymentId = paidPayment?.Id,
                            Amount = computedRefund,
                            RefundType = refundType,
                            Status = "Pending",
                            Reason = $"Hoàn tiền theo RMA #{returnRequest.Id}: {returnRequest.Reason}",
                            Notes = breakdownNote,
                            ProcessedByUserId = adminUserId,
                            CreatedDate = now
                        });
                    }
                    else if (string.Equals(activeRefund.Status, "Pending", StringComparison.OrdinalIgnoreCase))
                    {
                        activeRefund.Amount = computedRefund;
                        activeRefund.RefundType = refundType;
                        activeRefund.PaymentId = activeRefund.PaymentId ?? paidPayment?.Id;
                        activeRefund.Notes = breakdownNote;
                        activeRefund.ProcessedByUserId = adminUserId;
                        _unitOfWork.Refunds.Update(activeRefund);
                    }
                }

                _unitOfWork.Complete();
                tx.Commit();
            }
        }
    }
}
