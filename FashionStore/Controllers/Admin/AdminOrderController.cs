using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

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
        public ActionResult Index(string status = null, int page = 1)
        {
            var orders = status != null
                ? _orderService.GetOrdersByStatus(status).ToList()
                : _orderService.GetAll().OrderByDescending(o => o.OrderDate).ToList();

            int pageSize = 10;
            int totalCount = orders.Count;
            var pagedOrders = orders.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Orders = pagedOrders;
            ViewBag.CurrentStatus = status;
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
                _shipmentService.SaveShipment(orderId, shippingCompany, trackingNumber, status, shippingFee, notes);
                _auditLogService.Log("Shipment", orderId, "Update", Session["UserId"] as int?, "Status", null, $"{shippingCompany} / {trackingNumber} ({status})", Request?.UserHostAddress, $"Cập nhật vận đơn đơn hàng #{orderId}");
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
                var current = _orderService.GetById(orderId);
                var oldStatus = current?.Status;
                _orderService.UpdateOrderStatus(orderId, status);
                _auditLogService.Log("Order", orderId, "Update", Session["UserId"] as int?, "Status", oldStatus, status, Request?.UserHostAddress, $"Đổi trạng thái đơn hàng #{orderId}");
                return Json(new { success = true, message = "Cập nhật trạng thái thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}


