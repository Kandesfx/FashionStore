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

        public IEnumerable<Return> GetAll(string status = null, string returnType = null)
        {
            var list = _unitOfWork.Returns.GetAllWithDetails();
            if (!string.IsNullOrWhiteSpace(status))
            {
                list = list.Where(r => string.Equals(r.Status, status.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(returnType))
            {
                list = list.Where(r => string.Equals(r.ReturnType, returnType.Trim(), StringComparison.OrdinalIgnoreCase));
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

        public Return CreateReturnRequest(
            int userId,
            int orderId,
            string returnType,
            string reason,
            string description,
            string bankName = null,
            string bankAccount = null,
            string bankOwner = null,
            string exchangeRequest = null)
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

            if (normalizedType == "Exchange" && string.IsNullOrWhiteSpace(exchangeRequest))
                throw new ArgumentException("Vui lòng ghi rõ size, màu sắc hoặc sản phẩm bạn muốn đổi sang.");

            bool anyBankFilled = !string.IsNullOrWhiteSpace(bankName) ||
                                 !string.IsNullOrWhiteSpace(bankAccount) ||
                                 !string.IsNullOrWhiteSpace(bankOwner);
            if (normalizedType == "Return" && anyBankFilled &&
                (string.IsNullOrWhiteSpace(bankName) || string.IsNullOrWhiteSpace(bankAccount) || string.IsNullOrWhiteSpace(bankOwner)))
            {
                throw new ArgumentException("Vui lòng nhập đầy đủ Tên ngân hàng, Số tài khoản và Tên chủ tài khoản để nhận tiền hoàn.");
            }

            var hasOpenReturn = _unitOfWork.Returns.GetByOrderId(orderId)
                .Any(r => !string.Equals(r.Status, "Rejected", StringComparison.OrdinalIgnoreCase));
            if (hasOpenReturn)
                throw new InvalidOperationException("Đơn hàng này đã có yêu cầu đổi/trả đang được xử lý hoặc đã hoàn tất.");

            var storedDescription = Return.BuildDescriptionWithCustomerMeta(
                description,
                normalizedType == "Return" ? bankName : null,
                normalizedType == "Return" ? bankAccount : null,
                normalizedType == "Return" ? bankOwner : null,
                null,
                normalizedType == "Exchange" ? exchangeRequest : null);

            var entity = new Return
            {
                OrderId = orderId,
                ReturnType = normalizedType,
                Status = "Requested",
                Reason = reason.Trim(),
                Description = string.IsNullOrWhiteSpace(storedDescription) ? null : storedDescription,
                RequestedDate = DateTime.Now
            };

            _unitOfWork.Returns.Add(entity);
            _unitOfWork.Complete();
            return entity;
        }

        public void SubmitCustomerReturnInfo(
            int returnId,
            int userId,
            string returnCarrier,
            string returnTrackingNumber,
            string bankName,
            string bankAccount,
            string bankOwner)
        {
            var returnRequest = _unitOfWork.Returns.GetWithDetails(returnId);
            if (returnRequest == null || returnRequest.Order == null || returnRequest.Order.UserId != userId)
                throw new InvalidOperationException("Không tìm thấy yêu cầu đổi/trả hoặc bạn không có quyền cập nhật.");

            if (string.Equals(returnRequest.Status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(returnRequest.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Yêu cầu này đã kết thúc, không thể cập nhật thêm thông tin.");
            }

            bool isExchange = string.Equals(returnRequest.ReturnType, "Exchange", StringComparison.OrdinalIgnoreCase);

            var newTracking = returnTrackingNumber?.Trim();
            var newCarrier = returnCarrier?.Trim();
            if (!string.IsNullOrWhiteSpace(newTracking))
            {
                if (!string.Equals(returnRequest.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Chỉ có thể gửi mã vận đơn hàng hoàn sau khi cửa hàng đã duyệt yêu cầu.");
                }
                returnRequest.ReturnTrackingNumber = newTracking.Length > 100 ? newTracking.Substring(0, 100) : newTracking;
            }
            else
            {
                newCarrier = returnRequest.CustomerReturnCarrier;
            }

            var finalBank = returnRequest.CustomerBankName;
            var finalAcc = returnRequest.CustomerBankAccount;
            var finalOwner = returnRequest.CustomerBankOwner;

            if (!isExchange)
            {
                bool bankSubmitted = !string.IsNullOrWhiteSpace(bankName) ||
                                     !string.IsNullOrWhiteSpace(bankAccount) ||
                                     !string.IsNullOrWhiteSpace(bankOwner);
                if (bankSubmitted)
                {
                    if (string.IsNullOrWhiteSpace(bankName) ||
                        string.IsNullOrWhiteSpace(bankAccount) ||
                        string.IsNullOrWhiteSpace(bankOwner))
                    {
                        throw new ArgumentException("Vui lòng nhập đầy đủ Tên ngân hàng, Số tài khoản và Tên chủ tài khoản.");
                    }
                    finalBank = bankName.Trim();
                    finalAcc = bankAccount.Trim();
                    finalOwner = bankOwner.Trim();
                }
            }

            if (string.IsNullOrWhiteSpace(newTracking) &&
                (isExchange || (string.IsNullOrWhiteSpace(bankName) && string.IsNullOrWhiteSpace(bankAccount) && string.IsNullOrWhiteSpace(bankOwner))))
            {
                throw new ArgumentException("Vui lòng nhập thông tin cần gửi cho cửa hàng.");
            }

            returnRequest.Description = Return.BuildDescriptionWithCustomerMeta(
                returnRequest.CleanDescription,
                isExchange ? null : finalBank,
                isExchange ? null : finalAcc,
                isExchange ? null : finalOwner,
                newCarrier,
                returnRequest.ExchangeRequestDetail);

            using (var tx = _unitOfWork.BeginTransaction())
            {
                _unitOfWork.Returns.Update(returnRequest);

                // Đồng bộ thông tin tài khoản nhận hoàn tiền vào phiếu Refund đang chờ xử lý nếu có
                if (!isExchange && !string.IsNullOrWhiteSpace(finalBank) && !string.IsNullOrWhiteSpace(finalAcc))
                {
                    var pendingRefunds = _unitOfWork.Refunds.GetByOrderId(returnRequest.OrderId)
                        .Where(rf => string.Equals(rf.Status, "Pending", StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(rf.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    var bankSummary = $"TK nhận hoàn: {finalBank} - {finalAcc} ({finalOwner})";
                    foreach (var rf in pendingRefunds)
                    {
                        var baseNote = string.IsNullOrWhiteSpace(rf.Notes) ? string.Empty : rf.Notes;
                        var idx = baseNote.IndexOf(" | TK nhận hoàn:", StringComparison.OrdinalIgnoreCase);
                        if (idx >= 0) baseNote = baseNote.Substring(0, idx);
                        var combined = string.IsNullOrWhiteSpace(baseNote) ? bankSummary : $"{baseNote} | {bankSummary}";
                        rf.Notes = combined.Length > 500 ? combined.Substring(0, 500) : combined;
                        _unitOfWork.Refunds.Update(rf);
                    }
                }

                _unitOfWork.Complete();
                tx.Commit();
            }
        }

        public void ConfirmExchangeReceived(int returnId, int userId)
        {
            var returnRequest = _unitOfWork.Returns.GetWithDetails(returnId);
            if (returnRequest == null || returnRequest.Order == null || returnRequest.Order.UserId != userId)
                throw new InvalidOperationException("Không tìm thấy yêu cầu đổi hàng hoặc bạn không có quyền xác nhận.");

            if (!string.Equals(returnRequest.ReturnType, "Exchange", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chức năng này chỉ áp dụng cho yêu cầu đổi sản phẩm.");

            if (!string.Equals(returnRequest.Status, "Received", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ có thể xác nhận đã nhận hàng đổi khi cửa hàng đã tiếp nhận và gửi hàng đổi mới.");

            var now = DateTime.Now;
            returnRequest.Status = "Completed";
            if (!returnRequest.CompletedDate.HasValue)
                returnRequest.CompletedDate = now;

            _unitOfWork.Returns.Update(returnRequest);
            _unitOfWork.Complete();
        }

        public void CancelByCustomer(int returnId, int userId)
        {
            var returnRequest = _unitOfWork.Returns.GetWithDetails(returnId);
            if (returnRequest == null || returnRequest.Order == null || returnRequest.Order.UserId != userId)
                throw new InvalidOperationException("Không tìm thấy yêu cầu đổi/trả hoặc bạn không có quyền hủy.");

            if (!string.Equals(returnRequest.Status, "Requested", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ có thể hủy yêu cầu khi cửa hàng chưa duyệt xử lý.");

            returnRequest.Status = "Rejected";
            returnRequest.Notes = Return.BuildNotesWithFeeMeta(
                "Khách hàng tự hủy yêu cầu.",
                returnRequest.FaultParty,
                0m,
                0m,
                false,
                0m,
                returnRequest.ExchangeTrackingNumber);

            _unitOfWork.Returns.Update(returnRequest);
            _unitOfWork.Complete();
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
            decimal? customRefundAmount = null,
            string exchangeTrackingNumber = null)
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
            var effectiveExTrack = !isExchange
                ? null
                : (exchangeTrackingNumber != null ? exchangeTrackingNumber.Trim() : returnRequest.ExchangeTrackingNumber);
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
                    computedRefund,
                    effectiveExTrack);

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

                    var bankSummary = returnRequest.HasRefundBankInfo
                        ? $" | TK nhận hoàn: {returnRequest.CustomerBankName} - {returnRequest.CustomerBankAccount} ({returnRequest.CustomerBankOwner})"
                        : string.Empty;

                    var breakdownNote =
                        $"Tiền hàng: {productPaidSubtotal:N0} đ" +
                        (effRefundOrigShip ? $" + Ship gốc: {originalShipping:N0} đ" : $" (Không hoàn ship gốc {originalShipping:N0} đ)") +
                        (effReturnShip > 0 ? $" - Phí trả hàng ({returnRequest.FaultPartyDisplay}): {effReturnShip:N0} đ" : $" (Shop chịu phí trả hàng - {returnRequest.FaultPartyDisplay})") +
                        $" => Hoàn: {computedRefund:N0} đ" +
                        bankSummary;

                    if (breakdownNote.Length > 500)
                        breakdownNote = breakdownNote.Substring(0, 500);

                    var refundType = computedRefund >= order.TotalAmount ? "Full" : "Partial";
                    var refundReason = $"Hoàn tiền theo RMA #{returnRequest.Id}: {returnRequest.Reason}";
                    if (refundReason.Length > 500)
                        refundReason = refundReason.Substring(0, 500);

                    if (activeRefund == null)
                    {
                        _unitOfWork.Refunds.Add(new Refund
                        {
                            OrderId = returnRequest.OrderId,
                            PaymentId = paidPayment?.Id,
                            Amount = computedRefund,
                            RefundType = refundType,
                            Status = "Pending",
                            Reason = refundReason,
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
