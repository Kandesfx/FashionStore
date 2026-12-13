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
        private readonly IShippingService _shippingService;
        private readonly IAuditLogService _auditLogService;

        public AdminReturnController(
            IReturnService returnService,
            IRefundService refundService,
            IShippingService shippingService,
            IAuditLogService auditLogService)
        {
            _returnService = returnService;
            _refundService = refundService;
            _shippingService = shippingService;
            _auditLogService = auditLogService;
        }

        // GET: AdminReturn
        public ActionResult Index(string status = null, string returnType = null)
        {
            var returns = _returnService.GetAll(status, returnType).ToList();
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentReturnType = returnType;
            return View("~/Views/Admin/Return/Index.cshtml", returns);
        }

        // GET: AdminReturn/Details/5
        public ActionResult Details(int id)
        {
            var item = _returnService.GetById(id);
            if (item == null)
                return HttpNotFound();

            var refunds = _refundService.GetByOrderId(item.OrderId).ToList();
            var order = item.Order;
            decimal originalShip = order != null ? Math.Max(0m, order.ShippingFee) : 0m;
            decimal totalOrderPaid = order != null ? Math.Max(0m, order.TotalAmount) : 0m;
            decimal orderProductPaid = Math.Max(0m, totalOrderPaid - originalShip);
            int totalQty = order?.OrderDetails?.Sum(d => d.Quantity) ?? 1;

            decimal suggestedShip = originalShip > 0 ? originalShip : 30000m;
            if (suggestedShip <= 0 && order != null && _shippingService != null)
            {
                var shipEst = _shippingService.CalculateShippingFee(new FashionStore.Models.Shipping.ShippingFeeRequest
                {
                    ToProvinceName = order.ShippingAddress,
                    DeliveryMode = "standard",
                    TotalQuantity = Math.Max(1, totalQty),
                    OrderSubtotal = orderProductPaid
                });
                suggestedShip = shipEst.Fee;
            }

            ViewBag.Refunds = refunds;
            ViewBag.OrderSubtotal = orderProductPaid;
            ViewBag.OriginalShippingFee = originalShip;
            ViewBag.SuggestedReturnShippingFee = suggestedShip;
            ViewBag.AlreadyRefunded = refunds
                .Where(rf => !string.Equals(rf.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
                .Sum(rf => rf.Amount);

            var exchangeSummary = _returnService.GetExchangeSummary(item);
            ViewBag.ExchangeSummary = exchangeSummary;

            if (string.Equals(item.ReturnType, "Exchange", StringComparison.OrdinalIgnoreCase))
            {
                var details = order?.OrderDetails?.ToList() ?? new System.Collections.Generic.List<FashionStore.Models.Entities.OrderDetail>();
                var orderItems = details.Select(d => new
                {
                    orderDetailId = d.Id,
                    productId = d.ProductId,
                    variantId = d.ProductVariantId,
                    productName = d.Product?.ProductName ?? ("SP #" + d.ProductId),
                    variantLabel = string.Join(" / ", new[] { d.Size, d.Color }.Where(x => !string.IsNullOrWhiteSpace(x))),
                    quantity = d.Quantity,
                    unitPrice = d.UnitPrice
                }).ToList();

                var keepProductIds = details.Select(d => d.ProductId).Distinct().ToList();
                if (item.ExchangeTargetProductId.HasValue && !keepProductIds.Contains(item.ExchangeTargetProductId.Value))
                    keepProductIds.Add(item.ExchangeTargetProductId.Value);

                ViewBag.OrderItemsJson = Newtonsoft.Json.JsonConvert.SerializeObject(orderItems);
                ViewBag.ExchangeCatalogJson = Newtonsoft.Json.JsonConvert.SerializeObject(_returnService.GetExchangeCatalog(keepProductIds));
            }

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
            bool createRefund = false,
            string faultParty = null,
            decimal? returnShippingFee = null,
            decimal? exchangeShippingFee = null,
            bool refundOriginalShipping = false,
            decimal? customRefundAmount = null,
            string exchangeTrackingNumber = null,
            bool deductExchangeInventory = false,
            int? exchangeFromOrderDetailId = null,
            int? exchangeQuantity = null,
            int? exchangeTargetProductId = null,
            int? exchangeTargetVariantId = null)
        {
            try
            {
                var adminId = (int)Session["UserId"];
                _returnService.UpdateReturnStatus(
                    id,
                    status,
                    adminId,
                    returnTrackingNumber,
                    notes,
                    restockInventory,
                    createRefund,
                    faultParty,
                    returnShippingFee,
                    exchangeShippingFee,
                    refundOriginalShipping,
                    customRefundAmount,
                    exchangeTrackingNumber,
                    deductExchangeInventory,
                    exchangeFromOrderDetailId,
                    exchangeQuantity,
                    exchangeTargetProductId,
                    exchangeTargetVariantId);

                _auditLogService.Log("Return", id, "Update", adminId, "Status", null, status, Request?.UserHostAddress,
                    $"Xử lý RMA #{id} -> {status} (Lỗi: {faultParty ?? "N/A"}, Ship hoàn: {returnShippingFee ?? 0:N0} đ)");
                TempData["SuccessMessage"] = "Đã cập nhật trạng thái đổi/trả hàng và thông báo cho khách hàng.";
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
            var returnByOrder = new System.Collections.Generic.Dictionary<int, FashionStore.Models.Entities.Return>();
            foreach (var rf in refunds)
            {
                if (!returnByOrder.ContainsKey(rf.OrderId))
                {
                    var rma = _returnService.GetByOrderId(rf.OrderId)
                        .FirstOrDefault(r => string.Equals(r.ReturnType, "Return", StringComparison.OrdinalIgnoreCase) &&
                                             !string.Equals(r.Status, "Rejected", StringComparison.OrdinalIgnoreCase));
                    if (rma != null)
                        returnByOrder[rf.OrderId] = rma;
                }
            }

            ViewBag.CurrentStatus = status;
            ViewBag.ReturnByOrder = returnByOrder;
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
