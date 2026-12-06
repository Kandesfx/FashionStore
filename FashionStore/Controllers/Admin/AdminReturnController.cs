using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminReturnController : Controller
    {
        private readonly IReturnService _returnService;
        private readonly IRefundService _refundService;
        private readonly IAuditLogService _auditLogService;

        public AdminReturnController(
            IReturnService returnService,
            IRefundService refundService,
            IAuditLogService auditLogService)
        {
            _returnService = returnService;
            _refundService = refundService;
            _auditLogService = auditLogService;
        }

        // GET: AdminReturn
        public ActionResult Index(string status = null)
        {
            var returns = _returnService.GetAll(status).ToList();
            ViewBag.CurrentStatus = status;
            return View("~/Views/Admin/Return/Index.cshtml", returns);
        }

        // GET: AdminReturn/Details/5
        public ActionResult Details(int id)
        {
            var item = _returnService.GetById(id);
            if (item == null)
                return HttpNotFound();

            ViewBag.Refunds = _refundService.GetByOrderId(item.OrderId).ToList();
            return View("~/Views/Admin/Return/Details.cshtml", item);
        }

        // POST: AdminReturn/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateStatus(
            int id,
            string status,
            string returnTrackingNumber,
            string notes,
            bool restockInventory = false,
            bool createRefund = false)
        {
            try
            {
                var adminId = (int)Session["UserId"];
                _returnService.UpdateReturnStatus(id, status, adminId, returnTrackingNumber, notes, restockInventory, createRefund);
                _auditLogService.Log("Return", id, "Update", adminId, "Status", null, status, Request?.UserHostAddress, $"Xử lý yêu cầu đổi/trả #{id} -> {status}");
                TempData["SuccessMessage"] = "Đã cập nhật trạng thái đổi/trả hàng.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", new { id });
        }

        // GET: AdminReturn/Refunds
        public ActionResult Refunds(string status = null)
        {
            var refunds = _refundService.GetAll(status).ToList();
            ViewBag.CurrentStatus = status;
            return View("~/Views/Admin/Return/Refunds.cshtml", refunds);
        }

        // POST: AdminReturn/CreateRefund
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateRefund(int orderId, decimal amount, string refundType, string reason, string refundTransactionId, string notes)
        {
            try
            {
                var adminId = (int)Session["UserId"];
                var refund = _refundService.CreateRefund(orderId, amount, refundType, reason, refundTransactionId, notes, adminId);
                _auditLogService.Log("Refund", refund.Id, "Create", adminId, null, null, amount.ToString("N0"), Request?.UserHostAddress, $"Tạo hoàn tiền cho đơn #{orderId}");
                TempData["SuccessMessage"] = "Đã tạo phiếu hoàn tiền.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", "AdminOrder", new { id = orderId });
        }

        // POST: AdminReturn/UpdateRefundStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateRefundStatus(int id, string status, string refundTransactionId, string notes)
        {
            try
            {
                var adminId = (int)Session["UserId"];
                _refundService.UpdateRefundStatus(id, status, refundTransactionId, notes, adminId);
                _auditLogService.Log("Refund", id, "Update", adminId, "Status", null, status, Request?.UserHostAddress, $"Cập nhật hoàn tiền #{id} -> {status}");
                TempData["SuccessMessage"] = "Đã cập nhật trạng thái hoàn tiền.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Refunds");
        }
    }
}
