using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;
using FashionStore.Utilities;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminOrderController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly IShipmentService _shipmentService;
        private readonly IReturnService _returnService;
        private readonly IRefundService _refundService;
        private readonly IAuditLogService _auditLogService;

        public AdminOrderController(
            IOrderService orderService,
            IShipmentService shipmentService,
            IReturnService returnService,
            IRefundService refundService,
            IAuditLogService auditLogService)
        {
            _orderService = orderService;
            _shipmentService = shipmentService;
            _returnService = returnService;
            _refundService = refundService;
            _auditLogService = auditLogService;
        }

        // GET: Admin/Order
        public ActionResult Index(string status = null, string search = null, int page = 1)
        {
            var ordersQuery = !string.IsNullOrWhiteSpace(status)
                ? _orderService.GetOrdersByStatus(status).OrderByDescending(o => o.OrderDate).AsEnumerable()
                : _orderService.GetAll().OrderByDescending(o => o.OrderDate).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var q = search.Trim();
                bool hasDecodedId = OrderCodeHelper.TryDecodeOrderId(q, out int decodedOrderId);
                ordersQuery = ordersQuery.Where(o =>
                    (hasDecodedId && o.Id == decodedOrderId)
                    || (!string.IsNullOrEmpty(o.OrderCode) && o.OrderCode.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    || o.Id.ToString().Equals(q.TrimStart('#'), StringComparison.OrdinalIgnoreCase)
                    || (o.User != null && (
                        (!string.IsNullOrEmpty(o.User.FullName) && o.User.FullName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                        || (!string.IsNullOrEmpty(o.User.Username) && o.User.Username.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)))
                    || (!string.IsNullOrEmpty(o.RecipientName) && o.RecipientName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                    || (!string.IsNullOrEmpty(o.RecipientPhone) && o.RecipientPhone.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0));
            }

            var orders = ordersQuery.ToList();
            if (page < 1) page = 1;

            int pageSize = 10;
            int totalCount = orders.Count;
            var pagedOrders = orders.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Orders = pagedOrders;
            ViewBag.CurrentStatus = string.IsNullOrWhiteSpace(status) ? null : status.Trim();
            ViewBag.Search = search;
            ViewBag.TotalCount = totalCount;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return View("~/Views/Admin/Order/Index.cshtml");
        }

        // GET: Admin/Order/Details/5
        public ActionResult Details(int id)
        {
            var order = _orderService.GetById(id);
            if (order == null)
            {
                return HttpNotFound();
            }

            ViewBag.Shipment = _shipmentService.GetByOrderId(id).FirstOrDefault();
            ViewBag.Returns = _returnService.GetByOrderId(id).ToList();
            ViewBag.Refunds = _refundService.GetByOrderId(id).ToList();
            return View("~/Views/Admin/Order/Details.cshtml", order);
        }

        // POST: Admin/Order/SaveShipment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveShipment(int orderId, string shippingCompany, string trackingNumber, string status, decimal shippingFee = 0, string notes = null)
        {
            try
            {
                var orderCode = OrderCodeHelper.FormatOrderCode(orderId);
                _shipmentService.SaveShipment(orderId, shippingCompany, trackingNumber, status, shippingFee, notes);
                _auditLogService.Log("Shipment", orderId, "Update", Session["UserId"] as int?, "Status", null, $"{shippingCompany} / {trackingNumber} ({status})", Request?.UserHostAddress, $"Cập nhật vận đơn đơn hàng #{orderCode}");
                TempData["SuccessMessage"] = "Đã cập nhật thông tin vận đơn thành công.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", new { id = orderId });
        }

        // POST: Admin/Order/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateStatus(int orderId, string status)
        {
            try
            {
                if (string.Equals(status, "Delivered", StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new { success = false, message = "Trạng thái 'Đã nhận hàng' chỉ do khách hàng xác nhận sau khi nhận được hàng." });
                }

                var orderCode = OrderCodeHelper.FormatOrderCode(orderId);
                var current = _orderService.GetById(orderId);
                var oldStatus = current?.Status;
                _orderService.UpdateOrderStatus(orderId, status);
                _auditLogService.Log("Order", orderId, "Update", Session["UserId"] as int?, "Status", oldStatus, status, Request?.UserHostAddress, $"Đổi trạng thái đơn hàng #{orderCode}");
                return Json(new { success = true, message = "Cập nhật trạng thái thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}


