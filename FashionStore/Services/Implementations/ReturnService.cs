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

        private static string FormatVariantLabel(string size, string color, string fallback = "Mặc định")
        {
            var parts = new[] { size, color }.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
            return parts.Length > 0 ? string.Join(" / ", parts) : fallback;
        }

        public List<ExchangeProductOption> GetExchangeCatalog(IEnumerable<int> alwaysIncludeProductIds = null)
        {
            var keepIds = new HashSet<int>(alwaysIncludeProductIds ?? Enumerable.Empty<int>());
            var products = _unitOfWork.Products.Find(p => p.IsActive)
                .OrderBy(p => p.ProductName)
                .ToList();
            var activeVariants = _unitOfWork.ProductVariants.Find(v => v.IsActive)
                .OrderBy(v => v.Size)
                .ThenBy(v => v.Color)
                .ToList();
            var variantsByProduct = activeVariants
                .GroupBy(v => v.ProductId)
                .ToDictionary(g => g.Key, g => g.ToList());

            var result = new List<ExchangeProductOption>();
            foreach (var p in products)
            {
                variantsByProduct.TryGetValue(p.Id, out var pVariants);
                pVariants = pVariants ?? new List<ProductVariant>();
                bool hasVariants = pVariants.Any();
                bool hasStock = hasVariants ? pVariants.Any(v => v.Stock > 0) : p.Stock > 0;
                if (!hasStock && !keepIds.Contains(p.Id))
                    continue;

                decimal basePrice = p.DiscountPrice ?? p.Price;
                result.Add(new ExchangeProductOption
                {
                    ProductId = p.Id,
                    ProductName = p.ProductName,
                    BasePrice = basePrice,
                    ProductStock = p.Stock,
                    HasVariants = hasVariants,
                    Variants = pVariants.Select(v => new ExchangeVariantOption
                    {
                        VariantId = v.Id,
                        Size = v.Size ?? string.Empty,
                        Color = v.Color ?? string.Empty,
                        SKU = v.SKU ?? string.Empty,
                        Label = FormatVariantLabel(v.Size, v.Color, string.IsNullOrWhiteSpace(v.VariantName) ? "Mặc định" : v.VariantName),
                        Price = v.Price.HasValue && v.Price.Value > 0 ? v.Price.Value : basePrice,
                        Stock = v.Stock
                    }).ToList()
                });
            }

            return result;
        }

        public ExchangeSummaryInfo GetExchangeSummary(Return returnRequest)
        {
            if (returnRequest == null)
                return null;

            var refIn = $"RMA-{returnRequest.Id}";
            var refOut = $"RMA-EX-{returnRequest.Id}";
            bool isRestocked = _unitOfWork.InventoryTransactions.Exists(
                it => it.ReferenceCode == refIn && it.TransactionType == "Return");
            bool isExchangeDeducted = _unitOfWork.InventoryTransactions.Exists(
                it => it.ReferenceCode == refOut && it.TransactionType == "Export");

            var info = new ExchangeSummaryInfo
            {
                IsRestocked = isRestocked,
                IsExchangeDeducted = isExchangeDeducted,
                FromOrderDetailId = returnRequest.ExchangeFromOrderDetailId,
                Quantity = returnRequest.ExchangeQuantity,
                TargetProductId = returnRequest.ExchangeTargetProductId,
                TargetVariantId = returnRequest.ExchangeTargetVariantId
            };

            var details = returnRequest.Order?.OrderDetails?.ToList() ?? new List<OrderDetail>();
            OrderDetail fromDetail = null;
            if (returnRequest.ExchangeFromOrderDetailId.HasValue)
            {
                fromDetail = details.FirstOrDefault(d => d.Id == returnRequest.ExchangeFromOrderDetailId.Value);
            }
            if (fromDetail == null && details.Count == 1)
            {
                fromDetail = details[0];
            }

            if (fromDetail != null)
            {
                info.FromOrderDetailId = fromDetail.Id;
                info.FromProductId = fromDetail.ProductId;
                info.FromVariantId = fromDetail.ProductVariantId;
                info.FromProductName = fromDetail.Product?.ProductName ?? $"SP #{fromDetail.ProductId}";
                info.FromVariantLabel = FormatVariantLabel(fromDetail.Size, fromDetail.Color);
                info.FromUnitPrice = fromDetail.UnitPrice;
                if (info.Quantity <= 0)
                    info.Quantity = fromDetail.Quantity;
            }

            if (returnRequest.ExchangeTargetProductId.HasValue)
            {
                var targetProduct = _unitOfWork.Products.GetById(returnRequest.ExchangeTargetProductId.Value);
                if (targetProduct != null)
                {
                    info.TargetProductName = targetProduct.ProductName;
                    decimal basePrice = targetProduct.DiscountPrice ?? targetProduct.Price;
                    info.TargetUnitPrice = basePrice;
                    info.CurrentTargetStock = targetProduct.Stock;

                    if (returnRequest.ExchangeTargetVariantId.HasValue)
                    {
                        var targetVariant = _unitOfWork.ProductVariants.GetById(returnRequest.ExchangeTargetVariantId.Value);
                        if (targetVariant != null && targetVariant.ProductId == targetProduct.Id)
                        {
                            info.TargetVariantLabel = FormatVariantLabel(
                                targetVariant.Size,
                                targetVariant.Color,
                                string.IsNullOrWhiteSpace(targetVariant.VariantName) ? "Mặc định" : targetVariant.VariantName);
                            if (targetVariant.Price.HasValue && targetVariant.Price.Value > 0)
                                info.TargetUnitPrice = targetVariant.Price.Value;
                            info.CurrentTargetStock = targetVariant.Stock;
                        }
                    }
                    else
                    {
                        info.TargetVariantLabel = "Mẫu mặc định";
                    }
                }
            }

            return info;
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
            string exchangeRequest = null,
            int? exchangeFromOrderDetailId = null,
            int? exchangeQuantity = null,
            int? exchangeTargetProductId = null,
            int? exchangeTargetVariantId = null)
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

            int? finalFromOdId = null;
            int? finalExQty = null;
            int? finalTargetProdId = null;
            int? finalTargetVarId = null;
            string finalExchangeRequest = null;

            if (normalizedType == "Exchange")
            {
                var orderDetails = order.OrderDetails?.ToList() ?? new List<OrderDetail>();
                if (!orderDetails.Any())
                    throw new InvalidOperationException("Đơn hàng không có chi tiết sản phẩm để đổi.");

                OrderDetail fromDetail = null;
                if (exchangeFromOrderDetailId.HasValue && exchangeFromOrderDetailId.Value > 0)
                    fromDetail = orderDetails.FirstOrDefault(d => d.Id == exchangeFromOrderDetailId.Value);
                else if (orderDetails.Count == 1)
                    fromDetail = orderDetails[0];

                if (fromDetail == null)
                    throw new ArgumentException("Vui lòng chọn sản phẩm trong đơn hàng bạn muốn đổi.");

                int qty = exchangeQuantity ?? 1;
                if (qty < 1 || qty > fromDetail.Quantity)
                    throw new ArgumentException($"Số lượng đổi phải từ 1 đến {fromDetail.Quantity}.");

                if (!exchangeTargetProductId.HasValue || exchangeTargetProductId.Value <= 0)
                    throw new ArgumentException("Vui lòng chọn sản phẩm và kích cỡ/màu sắc có sẵn muốn đổi sang.");

                var targetProduct = _unitOfWork.Products.GetById(exchangeTargetProductId.Value);
                if (targetProduct == null || !targetProduct.IsActive)
                    throw new ArgumentException("Sản phẩm muốn đổi sang hiện không tồn tại hoặc đã ngừng kinh doanh.");

                var activeTargetVariants = _unitOfWork.ProductVariants
                    .Find(v => v.ProductId == targetProduct.Id && v.IsActive)
                    .ToList();

                ProductVariant targetVariant = null;
                if (activeTargetVariants.Any())
                {
                    if (!exchangeTargetVariantId.HasValue || exchangeTargetVariantId.Value <= 0)
                        throw new ArgumentException("Vui lòng chọn Size / Màu sắc cụ thể của sản phẩm muốn đổi sang.");

                    targetVariant = activeTargetVariants.FirstOrDefault(v => v.Id == exchangeTargetVariantId.Value);
                    if (targetVariant == null)
                        throw new ArgumentException("Phiên bản Size / Màu sắc bạn chọn không thuộc sản phẩm này hoặc không còn hoạt động.");

                    if (targetVariant.Stock < qty)
                        throw new InvalidOperationException($"Phiên bản '{targetProduct.ProductName} ({FormatVariantLabel(targetVariant.Size, targetVariant.Color)})' hiện chỉ còn {targetVariant.Stock} sản phẩm trong kho.");
                }
                else
                {
                    if (targetProduct.Stock < qty)
                        throw new InvalidOperationException($"Sản phẩm '{targetProduct.ProductName}' hiện chỉ còn {targetProduct.Stock} sản phẩm trong kho.");
                }

                finalFromOdId = fromDetail.Id;
                finalExQty = qty;
                finalTargetProdId = targetProduct.Id;
                finalTargetVarId = targetVariant?.Id;

                var fromLabel = FormatVariantLabel(fromDetail.Size, fromDetail.Color);
                var fromName = fromDetail.Product?.ProductName ?? $"SP #{fromDetail.ProductId}";
                var toLabel = targetVariant != null
                    ? FormatVariantLabel(targetVariant.Size, targetVariant.Color, string.IsNullOrWhiteSpace(targetVariant.VariantName) ? "Mặc định" : targetVariant.VariantName)
                    : "Mặc định";

                var autoSummary = $"{fromName} ({fromLabel}) x{qty} -> {targetProduct.ProductName} ({toLabel})";
                var extraNote = string.IsNullOrWhiteSpace(exchangeRequest) ? string.Empty : exchangeRequest.Trim();
                finalExchangeRequest = string.IsNullOrWhiteSpace(extraNote) ? autoSummary : $"{autoSummary} | {extraNote}";
            }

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
                finalExchangeRequest,
                finalFromOdId,
                finalExQty,
                finalTargetProdId,
                finalTargetVarId);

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
                returnRequest.ExchangeRequestDetail,
                returnRequest.ExchangeFromOrderDetailId,
                returnRequest.ExchangeQuantity > 0 ? (int?)returnRequest.ExchangeQuantity : null,
                returnRequest.ExchangeTargetProductId,
                returnRequest.ExchangeTargetVariantId);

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
            string exchangeTrackingNumber = null,
            bool deductExchangeInventory = true,
            int? exchangeFromOrderDetailId = null,
            int? exchangeQuantity = null,
            int? exchangeTargetProductId = null,
            int? exchangeTargetVariantId = null)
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

            var refCodeIn = $"RMA-{returnRequest.Id}";
            var refCodeOut = $"RMA-EX-{returnRequest.Id}";
            bool alreadyRestocked = _unitOfWork.InventoryTransactions.Exists(
                it => it.ReferenceCode == refCodeIn && it.TransactionType == "Return");
            bool alreadyExchangedOut = _unitOfWork.InventoryTransactions.Exists(
                it => it.ReferenceCode == refCodeOut && it.TransactionType == "Export");

            int? effFromOdId = returnRequest.ExchangeFromOrderDetailId;
            int effExQty = returnRequest.ExchangeQuantity;
            int? effTargetProdId = returnRequest.ExchangeTargetProductId;
            int? effTargetVarId = returnRequest.ExchangeTargetVariantId;

            if (isExchange && !alreadyExchangedOut &&
                (exchangeFromOrderDetailId.HasValue || exchangeTargetProductId.HasValue || exchangeQuantity.HasValue || exchangeTargetVariantId.HasValue))
            {
                var orderDetails = order.OrderDetails?.ToList() ?? new List<OrderDetail>();
                var candidateOdId = exchangeFromOrderDetailId ?? effFromOdId ?? (orderDetails.Count == 1 ? (int?)orderDetails[0].Id : null);
                var fromDetail = candidateOdId.HasValue
                    ? orderDetails.FirstOrDefault(d => d.Id == candidateOdId.Value)
                    : null;

                if (fromDetail != null)
                {
                    effFromOdId = fromDetail.Id;
                    int candidateQty = exchangeQuantity ?? (effExQty > 0 ? effExQty : 1);
                    if (candidateQty < 1 || candidateQty > fromDetail.Quantity)
                        throw new ArgumentException($"Số lượng đổi phải từ 1 đến {fromDetail.Quantity}.");
                    effExQty = candidateQty;
                }
                else if (exchangeFromOrderDetailId.HasValue)
                {
                    throw new ArgumentException("Sản phẩm gốc cần đổi không thuộc đơn hàng này.");
                }

                if (exchangeTargetProductId.HasValue && exchangeTargetProductId.Value > 0)
                {
                    var targetProduct = _unitOfWork.Products.GetById(exchangeTargetProductId.Value);
                    if (targetProduct == null || !targetProduct.IsActive)
                        throw new ArgumentException("Sản phẩm đổi mới không tồn tại hoặc đã ngừng kinh doanh.");

                    effTargetProdId = targetProduct.Id;
                    var activeVars = _unitOfWork.ProductVariants
                        .Find(v => v.ProductId == targetProduct.Id && v.IsActive)
                        .ToList();

                    if (activeVars.Any())
                    {
                        if (!exchangeTargetVariantId.HasValue || exchangeTargetVariantId.Value <= 0)
                            throw new ArgumentException("Vui lòng chọn Size / Màu sắc của sản phẩm đổi mới.");
                        var targetVar = activeVars.FirstOrDefault(v => v.Id == exchangeTargetVariantId.Value);
                        if (targetVar == null)
                            throw new ArgumentException("Biến thể Size / Màu sắc đã chọn không thuộc sản phẩm đổi mới.");
                        effTargetVarId = targetVar.Id;
                    }
                    else
                    {
                        effTargetVarId = null;
                    }

                    string summaryExReq = returnRequest.ExchangeRequestDetail;
                    if (fromDetail != null)
                    {
                        var fromName = fromDetail.Product?.ProductName ?? $"SP #{fromDetail.ProductId}";
                        var fromLbl = FormatVariantLabel(fromDetail.Size, fromDetail.Color);
                        var tv = effTargetVarId.HasValue ? _unitOfWork.ProductVariants.GetById(effTargetVarId.Value) : null;
                        var toLbl = tv != null
                            ? FormatVariantLabel(tv.Size, tv.Color, string.IsNullOrWhiteSpace(tv.VariantName) ? "Mặc định" : tv.VariantName)
                            : "Mặc định";
                        summaryExReq = $"{fromName} ({fromLbl}) x{Math.Max(1, effExQty)} -> {targetProduct.ProductName} ({toLbl})";
                    }

                    returnRequest.Description = Return.BuildDescriptionWithCustomerMeta(
                        returnRequest.CleanDescription,
                        null,
                        null,
                        null,
                        returnRequest.CustomerReturnCarrier,
                        summaryExReq,
                        effFromOdId,
                        effExQty > 0 ? (int?)effExQty : null,
                        effTargetProdId,
                        effTargetVarId);
                }
            }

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

                if (normalizedStatus == "Received" || normalizedStatus == "Completed")
                {
                    Product exchangeTargetProduct = null;
                    ProductVariant exchangeTargetVariant = null;

                    // 1. Kiểm tra đủ tồn kho hàng đổi mới TRƯỚC khi cộng kho hàng cũ
                    if (isExchange && deductExchangeInventory && !alreadyExchangedOut)
                    {
                        if (!effTargetProdId.HasValue || effExQty <= 0)
                            throw new InvalidOperationException("Yêu cầu đổi chưa chọn sản phẩm / Size / Màu đổi mới để tự động trừ kho. Vui lòng chọn mẫu đổi hoặc bỏ tick 'Tự động trừ kho hàng đổi mới'.");

                        exchangeTargetProduct = _unitOfWork.Products.GetById(effTargetProdId.Value);
                        if (exchangeTargetProduct == null || !exchangeTargetProduct.IsActive)
                            throw new InvalidOperationException("Sản phẩm đổi mới không tồn tại hoặc đã ngừng bán, không thể xuất kho.");

                        var activeTargetVars = _unitOfWork.ProductVariants
                            .Find(v => v.ProductId == exchangeTargetProduct.Id && v.IsActive)
                            .ToList();

                        if (activeTargetVars.Any())
                        {
                            if (!effTargetVarId.HasValue)
                                throw new InvalidOperationException($"Sản phẩm '{exchangeTargetProduct.ProductName}' có biến thể Size/Màu, vui lòng chọn biến thể cụ thể để xuất kho.");

                            exchangeTargetVariant = activeTargetVars.FirstOrDefault(v => v.Id == effTargetVarId.Value);
                            if (exchangeTargetVariant == null)
                                throw new InvalidOperationException("Biến thể Size/Màu đổi mới không còn hoạt động.");
                            if (exchangeTargetVariant.Stock < effExQty)
                                throw new InvalidOperationException($"Tồn kho '{exchangeTargetProduct.ProductName} ({FormatVariantLabel(exchangeTargetVariant.Size, exchangeTargetVariant.Color)})' chỉ còn {exchangeTargetVariant.Stock}, không đủ {effExQty} sản phẩm để xuất đổi.");
                        }
                        else
                        {
                            if (exchangeTargetProduct.Stock < effExQty)
                                throw new InvalidOperationException($"Tồn kho '{exchangeTargetProduct.ProductName}' chỉ còn {exchangeTargetProduct.Stock}, không đủ {effExQty} sản phẩm để xuất đổi.");
                        }
                    }

                    // 2. Cộng kho hàng cũ trả về (idempotent theo ReferenceCode = RMA-{returnId})
                    if (restockInventory && !alreadyRestocked && returnRequest.Order?.OrderDetails != null)
                    {
                        if (isExchange && effFromOdId.HasValue)
                        {
                            var fromDetail = returnRequest.Order.OrderDetails.FirstOrDefault(d => d.Id == effFromOdId.Value);
                            if (fromDetail != null)
                            {
                                int restockQty = Math.Min(fromDetail.Quantity, Math.Max(1, effExQty));
                                var oldProduct = _unitOfWork.Products.GetById(fromDetail.ProductId);
                                if (oldProduct != null)
                                {
                                    oldProduct.Stock += restockQty;
                                    _unitOfWork.Products.Update(oldProduct);
                                }

                                if (fromDetail.ProductVariantId.HasValue)
                                {
                                    var oldVariant = _unitOfWork.ProductVariants.GetById(fromDetail.ProductVariantId.Value);
                                    if (oldVariant != null)
                                    {
                                        oldVariant.Stock += restockQty;
                                        _unitOfWork.ProductVariants.Update(oldVariant);
                                    }
                                }

                                var oldLabel = FormatVariantLabel(fromDetail.Size, fromDetail.Color);
                                var noteIn = $"Nhập kho hàng cũ từ đổi sản phẩm #{returnRequest.Id} (Đơn #{returnRequest.OrderId} — {oldLabel})";
                                if (noteIn.Length > 500) noteIn = noteIn.Substring(0, 500);

                                _unitOfWork.InventoryTransactions.Add(new InventoryTransaction
                                {
                                    ProductId = fromDetail.ProductId,
                                    ProductVariantId = fromDetail.ProductVariantId,
                                    OrderId = returnRequest.OrderId,
                                    UnitCost = fromDetail.CostPrice ?? oldProduct?.CostPrice,
                                    TransactionType = "Return",
                                    Quantity = restockQty,
                                    ReferenceCode = refCodeIn,
                                    Notes = noteIn,
                                    CreatedByUserId = adminUserId,
                                    CreatedDate = now
                                });
                            }
                        }
                        else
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

                                var noteRet = $"Hoàn kho từ yêu cầu đổi/trả #{returnRequest.Id} (Đơn #{returnRequest.OrderId})";
                                if (noteRet.Length > 500) noteRet = noteRet.Substring(0, 500);

                                _unitOfWork.InventoryTransactions.Add(new InventoryTransaction
                                {
                                    ProductId = detail.ProductId,
                                    ProductVariantId = detail.ProductVariantId,
                                    OrderId = returnRequest.OrderId,
                                    UnitCost = detail.CostPrice ?? product?.CostPrice,
                                    TransactionType = "Return",
                                    Quantity = detail.Quantity,
                                    ReferenceCode = refCodeIn,
                                    Notes = noteRet,
                                    CreatedByUserId = adminUserId,
                                    CreatedDate = now
                                });
                            }
                        }
                    }

                    // 3. Trừ kho hàng đổi mới xuất gửi khách (idempotent theo ReferenceCode = RMA-EX-{returnId})
                    if (isExchange && deductExchangeInventory && !alreadyExchangedOut && exchangeTargetProduct != null)
                    {
                        if (exchangeTargetVariant != null)
                        {
                            exchangeTargetVariant.Stock -= effExQty;
                            _unitOfWork.ProductVariants.Update(exchangeTargetVariant);
                            exchangeTargetProduct.Stock = Math.Max(0, exchangeTargetProduct.Stock - effExQty);
                        }
                        else
                        {
                            exchangeTargetProduct.Stock -= effExQty;
                        }
                        _unitOfWork.Products.Update(exchangeTargetProduct);

                        var targetLabel = exchangeTargetVariant != null
                            ? FormatVariantLabel(exchangeTargetVariant.Size, exchangeTargetVariant.Color, string.IsNullOrWhiteSpace(exchangeTargetVariant.VariantName) ? "Mặc định" : exchangeTargetVariant.VariantName)
                            : "Mẫu mặc định";
                        var noteOut = $"Xuất kho hàng đổi mới cho yêu cầu #{returnRequest.Id} (Đơn #{returnRequest.OrderId} — {targetLabel})";
                        if (noteOut.Length > 500) noteOut = noteOut.Substring(0, 500);

                        _unitOfWork.InventoryTransactions.Add(new InventoryTransaction
                        {
                            ProductId = exchangeTargetProduct.Id,
                            ProductVariantId = exchangeTargetVariant?.Id,
                            OrderId = returnRequest.OrderId,
                            UnitCost = exchangeTargetProduct.CostPrice,
                            TransactionType = "Export",
                            Quantity = effExQty,
                            ReferenceCode = refCodeOut,
                            Notes = noteOut,
                            CreatedByUserId = adminUserId,
                            CreatedDate = now
                        });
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
