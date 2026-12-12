using FashionStore.Models.Entities;
using FashionStore.Models.SePay;
using FashionStore.Models.ViewModels;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Configuration;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace FashionStore.Services.Implementations
{
    public class SePayService : ISePayService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICartService _cartService;

        private readonly string _bankCode;
        private readonly string _accountNumber;
        private readonly string _accountName;
        private readonly string _orderPrefix;
        private readonly string _webhookApiKey;

        public SePayService(IUnitOfWork unitOfWork, ICartService cartService)
        {
            _unitOfWork = unitOfWork;
            _cartService = cartService;

            _bankCode = (ConfigurationManager.AppSettings["SePay:BankCode"] ?? string.Empty).Trim();
            _accountNumber = (ConfigurationManager.AppSettings["SePay:AccountNumber"] ?? string.Empty).Trim();
            _accountName = (ConfigurationManager.AppSettings["SePay:AccountName"] ?? string.Empty).Trim();
            _orderPrefix = (ConfigurationManager.AppSettings["SePay:OrderPrefix"] ?? "FS").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(_orderPrefix))
            {
                _orderPrefix = "FS";
            }
            _webhookApiKey = (ConfigurationManager.AppSettings["SePay:WebhookApiKey"] ?? string.Empty).Trim();
        }

        public SePayPaymentViewModel CreatePaymentViewModel(int orderId, decimal amount)
        {
            // SePay recognizes a suffix of at least six characters for this prefix.
            var transferContent = $"{_orderPrefix}{orderId:D6}";
            var amountVnd = (long)Math.Round(Math.Max(0, amount), MidpointRounding.AwayFromZero);

            bool isConfigured = !string.IsNullOrWhiteSpace(_bankCode) && !string.IsNullOrWhiteSpace(_accountNumber);
            string qrUrl = isConfigured
                ? $"https://qr.sepay.vn/img?acc={Uri.EscapeDataString(_accountNumber)}&bank={Uri.EscapeDataString(_bankCode)}&amount={amountVnd}&des={Uri.EscapeDataString(transferContent)}&template=compact"
                : string.Empty;

            return new SePayPaymentViewModel
            {
                OrderId = orderId,
                Amount = amountVnd,
                BankCode = _bankCode,
                AccountNumber = _accountNumber,
                AccountName = _accountName,
                TransferContent = transferContent,
                QrCodeUrl = qrUrl,
                IsConfigured = isConfigured,
                ConfigWarning = isConfigured
                    ? null
                    : "Chưa cấu hình thông tin tài khoản ngân hàng SePay (SePay:BankCode, SePay:AccountNumber) trong Secrets.config."
            };
        }

        public bool ValidateWebhookApiKey(string authorizationHeader)
        {
            if (string.IsNullOrWhiteSpace(_webhookApiKey) || string.IsNullOrWhiteSpace(authorizationHeader))
                return false;

            const string prefix = "Apikey ";
            if (!authorizationHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            var providedKey = authorizationHeader.Substring(prefix.Length).Trim();
            return FixedTimeEquals(providedKey, _webhookApiKey);
        }

        public int? ExtractOrderId(SePayWebhookPayload payload)
        {
            if (payload == null)
                return null;

            var escapedPrefix = Regex.Escape(_orderPrefix);
            var pattern = $@"\b{escapedPrefix}(\d+)\b";

            if (!string.IsNullOrWhiteSpace(payload.Code))
            {
                var codeTrimmed = payload.Code.Trim();
                if (int.TryParse(codeTrimmed, out int directId) && directId > 0)
                    return directId;

                var codeMatch = Regex.Match(codeTrimmed, pattern, RegexOptions.IgnoreCase);
                if (codeMatch.Success && int.TryParse(codeMatch.Groups[1].Value, out int parsedFromCode) && parsedFromCode > 0)
                    return parsedFromCode;
            }

            if (!string.IsNullOrWhiteSpace(payload.Content))
            {
                var contentMatch = Regex.Match(payload.Content, pattern, RegexOptions.IgnoreCase);
                if (contentMatch.Success && int.TryParse(contentMatch.Groups[1].Value, out int parsedFromContent) && parsedFromContent > 0)
                    return parsedFromContent;
            }

            return null;
        }

        public SePayWebhookResult ProcessWebhook(SePayWebhookPayload payload)
        {
            if (payload == null)
            {
                return new SePayWebhookResult { Success = false, Message = "Payload trống" };
            }

            // Chỉ xử lý giao dịch tiền vào
            if (!string.Equals(payload.TransferType, "in", StringComparison.OrdinalIgnoreCase) || payload.TransferAmount <= 0)
            {
                return new SePayWebhookResult { Success = true, Message = "Bỏ qua giao dịch không phải tiền vào" };
            }

            if (!string.Equals(payload.AccountNumber?.Trim(), _accountNumber, StringComparison.Ordinal) ||
                (string.IsNullOrWhiteSpace(_accountNumber) && ConfigurationManager.AppSettings["FashionStore:Production"] == "true"))
            {
                return new SePayWebhookResult { Success = true, Message = "Bỏ qua giao dịch của tài khoản khác" };
            }

            var transactionId = payload.Id.ToString(CultureInfo.InvariantCulture);

            // Idempotency: chống xử lý trùng cùng một giao dịch SePay
            if (_unitOfWork.Payments.ExistsByTransactionId(transactionId))
            {
                return new SePayWebhookResult
                {
                    Success = true,
                    AlreadyProcessed = true,
                    Message = "Giao dịch đã được xử lý trước đó"
                };
            }

            var orderId = ExtractOrderId(payload);
            if (!orderId.HasValue)
            {
                return new SePayWebhookResult
                {
                    Success = true,
                    Message = "Không tìm thấy mã đơn hàng trong nội dung chuyển khoản"
                };
            }

            var order = _unitOfWork.Orders.GetById(orderId.Value);
            if (order == null)
            {
                return new SePayWebhookResult
                {
                    Success = true,
                    OrderId = orderId,
                    Message = "Không tìm thấy đơn hàng tương ứng"
                };
            }

            if (!string.Equals(order.PaymentMethod, "SePay", StringComparison.OrdinalIgnoreCase))
            {
                return new SePayWebhookResult { Success = true, Message = "Đơn hàng dùng phương thức thanh toán khác" };
            }

            if (!string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                return new SePayWebhookResult
                {
                    Success = true,
                    OrderId = order.Id,
                    Message = $"Đơn hàng #{order.Id} đang ở trạng thái {order.Status}, bỏ qua cập nhật"
                };
            }

            DateTime paidDate = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(payload.TransactionDate) &&
                DateTime.TryParseExact(payload.TransactionDate.Trim(), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate))
            {
                paidDate = parsedDate;
            }

            var expectedAmount = Math.Round(order.TotalAmount, MidpointRounding.AwayFromZero);

            // Chuyển thiếu tiền: ghi nhận trạng thái Partial để admin kiểm tra, không tự duyệt Paid
            if (payload.TransferAmount < expectedAmount)
            {
                _unitOfWork.Payments.Add(new Payment
                {
                    OrderId = order.Id,
                    PaymentMethod = "SePay",
                    Status = "Partial",
                    Amount = payload.TransferAmount,
                    TransactionId = transactionId,
                    ReferenceCode = payload.ReferenceCode,
                    Notes = $"Chuyển thiếu tiền ({payload.TransferAmount:N0}/{expectedAmount:N0}đ). [{payload.Gateway}] {payload.Content}",
                    PaidDate = paidDate,
                    CreatedDate = DateTime.Now
                });
                _unitOfWork.Complete();

                return new SePayWebhookResult
                {
                    Success = true,
                    OrderId = order.Id,
                    Message = "Đã ghi nhận giao dịch chuyển thiếu tiền"
                };
            }

            using (var tx = _unitOfWork.BeginTransaction())
            {
                _unitOfWork.Payments.Add(new Payment
                {
                    OrderId = order.Id,
                    PaymentMethod = "SePay",
                    Status = "Paid",
                    Amount = payload.TransferAmount,
                    TransactionId = transactionId,
                    ReferenceCode = payload.ReferenceCode,
                    Notes = $"[{payload.Gateway}] {payload.Content}",
                    PaidDate = paidDate,
                    CreatedDate = DateTime.Now
                });

                order.Status = "Paid";
                order.UpdatedDate = DateTime.Now;
                _unitOfWork.Orders.Update(order);
                _unitOfWork.Complete();

                if (order.UserId > 0)
                {
                    _cartService.ClearCart(order.UserId);
                }

                tx.Commit();
            }

            return new SePayWebhookResult
            {
                Success = true,
                OrderId = order.Id,
                Message = $"Đã xác nhận thanh toán đơn hàng #{order.Id}"
            };
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            var bytesA = Encoding.UTF8.GetBytes(a ?? string.Empty);
            var bytesB = Encoding.UTF8.GetBytes(b ?? string.Empty);

            int diff = bytesA.Length ^ bytesB.Length;
            int minLength = Math.Min(bytesA.Length, bytesB.Length);
            for (int i = 0; i < minLength; i++)
            {
                diff |= bytesA[i] ^ bytesB[i];
            }
            return diff == 0;
        }
    }
}
