using System;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.SePay;
using FashionStore.Services.Interfaces;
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
                TempData["ErrorMessage"] = $"Đơn hàng #{order.Id} hiện ở trạng thái {order.Status}, không thể thanh toán.";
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
    }
}
