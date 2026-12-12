using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.SePay;
using FashionStore.Services.Interfaces;
using FashionStore.Utilities;
using Newtonsoft.Json;

namespace FashionStore.Controllers
{
    [AuthorizeRole("User", "Admin")]
    public class PaymentController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly ISePayService _sePayService;

        public PaymentController(IOrderService orderService, ISePayService sePayService)
        {
            _orderService = orderService;
            _sePayService = sePayService;
        }

        // GET: Payment/SePayQr?orderId=5
        [HttpGet]
        public ActionResult SePayQr(int orderId)
        {
            var userId = Session["UserId"] != null ? (int)Session["UserId"] : 0;
            var isAdmin = string.Equals(Session["Role"]?.ToString(), "Admin", StringComparison.OrdinalIgnoreCase);

            var order = _orderService.GetById(orderId);
            if (order == null || (order.UserId != userId && !isAdmin))
            {
                return HttpNotFound();
            }

            if (string.Equals(order.Status, "Paid", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("Confirmation", "Order", new { orderId = order.Id });
            }

            if (!string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = $"Đơn hàng #{order.OrderCode} hiện ở trạng thái {order.Status}, không thể thanh toán.";
                return RedirectToAction("Details", "Order", new { id = order.Id });
            }

            var model = _sePayService.CreatePaymentViewModel(order.Id, order.TotalAmount);
            return View(model);
        }

        // POST: Payment/SePayWebhook
        [AllowAnonymous]
        [HttpPost]
        public ActionResult SePayWebhook()
        {
            var authHeader = Request.Headers["Authorization"];
            if (!_sePayService.ValidateWebhookApiKey(authHeader))
            {
                Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                return Json(new { success = false, message = "Unauthorized" });
            }

            string rawBody;
            Request.InputStream.Position = 0;
            using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8))
            {
                rawBody = reader.ReadToEnd();
            }

            if (string.IsNullOrWhiteSpace(rawBody))
            {
                Response.StatusCode = (int)HttpStatusCode.BadRequest;
                return Json(new { success = false, message = "Empty payload" });
            }

            SePayWebhookPayload payload;
            try
            {
                payload = JsonConvert.DeserializeObject<SePayWebhookPayload>(rawBody);
            }
            catch (JsonException)
            {
                Response.StatusCode = (int)HttpStatusCode.BadRequest;
                return Json(new { success = false, message = "Invalid JSON payload" });
            }

            var result = _sePayService.ProcessWebhook(payload);
            return Json(new { success = result.Success, message = result.Message });
        }

        // POST: Payment/SimulateLocalPayment (chỉ phục vụ demo & test trên localhost)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SimulateLocalPayment(int orderId)
        {
            if (!Request.IsLocal || ConfigurationManager.AppSettings["FashionStore:Production"] == "true")
            {
                Response.StatusCode = (int)HttpStatusCode.Forbidden;
                return Json(new { success = false, message = "Chức năng giả lập chỉ hỗ trợ trên localhost." });
            }

            var userId = Session["UserId"] != null ? (int)Session["UserId"] : 0;
            var isAdmin = string.Equals(Session["Role"]?.ToString(), "Admin", StringComparison.OrdinalIgnoreCase);

            var order = _orderService.GetById(orderId);
            if (order == null || (order.UserId != userId && !isAdmin))
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng hợp lệ." });
            }

            if (string.Equals(order.Status, "Paid", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = true, message = $"Đơn hàng #{order.OrderCode} đã được thanh toán trước đó." });
            }

            if (!string.Equals(order.Status, "Pending", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { success = false, message = $"Đơn hàng #{order.OrderCode} đang ở trạng thái {order.Status}, không thể thanh toán." });
            }

            var orderPrefix = (ConfigurationManager.AppSettings["SePay:OrderPrefix"] ?? "FS").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(orderPrefix)) orderPrefix = "FS";

            var bankCode = ConfigurationManager.AppSettings["SePay:BankCode"] ?? "MBBank";
            var accountNumber = ConfigurationManager.AppSettings["SePay:AccountNumber"] ?? string.Empty;
            var transferCode = OrderCodeHelper.GenerateSePayTransferContent(order.Id, order.TotalAmount, orderPrefix);

            var payload = new SePayWebhookPayload
            {
                Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Gateway = string.IsNullOrWhiteSpace(bankCode) ? "MBBank" : bankCode,
                TransactionDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                AccountNumber = accountNumber,
                Code = transferCode,
                Content = $"Thanh toan don hang {transferCode} (Local Demo)",
                TransferType = "in",
                TransferAmount = Math.Round(order.TotalAmount, MidpointRounding.AwayFromZero),
                ReferenceCode = $"LOCAL{DateTime.Now:yyyyMMddHHmmss}"
            };

            var result = _sePayService.ProcessWebhook(payload);
            return Json(new { success = result.Success, message = result.Message });
        }
    }
}
