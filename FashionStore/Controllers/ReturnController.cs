using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    [AuthorizeRole("User", "Admin")]
    public class ReturnController : Controller
    {
        private readonly IReturnService _returnService;
        private readonly IOrderService _orderService;
        private readonly IRefundService _refundService;

        public ReturnController(
            IReturnService returnService,
            IOrderService orderService,
            IRefundService refundService)
        {
            _returnService = returnService;
            _orderService = orderService;
            _refundService = refundService;
        }

        private int CurrentUserId => (int)Session["UserId"];

        // GET: Return/MyReturns
        public ActionResult MyReturns()
        {
            var list = _returnService.GetByUserId(CurrentUserId).ToList();
            var refundByOrder = new Dictionary<int, FashionStore.Models.Entities.Refund>();
            foreach (var r in list)
            {
                if (!refundByOrder.ContainsKey(r.OrderId))
                {
                    var rf = _refundService.GetByOrderId(r.OrderId).FirstOrDefault();
                    if (rf != null)
                        refundByOrder[r.OrderId] = rf;
                }
            }
            ViewBag.RefundByOrder = refundByOrder;
            return View(list);
        }

        // GET: Return/Details/5
        public ActionResult Details(int id)
        {
            var rma = _returnService.GetById(id);
            if (rma == null || rma.Order == null || rma.Order.UserId != CurrentUserId)
                return HttpNotFound();

            var refunds = _refundService.GetByOrderId(rma.OrderId).ToList();
            ViewBag.Refunds = refunds;
            ViewBag.EstimatedReturnShipFee = rma.Order.ShippingFee > 0 ? rma.Order.ShippingFee : 30000m;
            if (string.Equals(rma.ReturnType, "Exchange", StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.ExchangeSummary = _returnService.GetExchangeSummary(rma);
            }
            return View(rma);
        }

        private void PopulateCreateViewBag(FashionStore.Models.Entities.Order order)
        {
            ViewBag.Order = order;
            ViewBag.EstimatedReturnShipFee = order != null && order.ShippingFee > 0 ? order.ShippingFee : 30000m;

            var details = order?.OrderDetails?.ToList() ?? new List<FashionStore.Models.Entities.OrderDetail>();
            var orderItems = details.Select(d => new
            {
                orderDetailId = d.Id,
                productId = d.ProductId,
                variantId = d.ProductVariantId,
                productName = d.Product?.ProductName ?? ("SP #" + d.ProductId),
                size = d.Size ?? string.Empty,
                color = d.Color ?? string.Empty,
                variantLabel = string.Join(" / ", new[] { d.Size, d.Color }.Where(x => !string.IsNullOrWhiteSpace(x))),
                quantity = d.Quantity,
                unitPrice = d.UnitPrice
            }).ToList();

            var productIds = details.Select(d => d.ProductId).Distinct().ToList();
            var catalog = _returnService.GetExchangeCatalog(productIds);

            ViewBag.OrderItemsJson = Newtonsoft.Json.JsonConvert.SerializeObject(orderItems);
            ViewBag.ExchangeCatalogJson = Newtonsoft.Json.JsonConvert.SerializeObject(catalog);
        }

        // GET: Return/Create?orderId=5
        public ActionResult Create(int orderId)
        {
            var order = _orderService.GetById(orderId);
            if (order == null || order.UserId != CurrentUserId)
                return HttpNotFound();

            if (!string.Equals(order.Status, "Delivered", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(order.Status, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Chỉ có thể yêu cầu đổi/trả cho đơn hàng đã giao thành công.";
                return RedirectToAction("Details", "Order", new { id = orderId });
            }

            var hasOpenReturn = _returnService.GetByOrderId(orderId)
                .Any(r => !string.Equals(r.Status, "Rejected", StringComparison.OrdinalIgnoreCase));
            if (hasOpenReturn)
            {
                TempData["ErrorMessage"] = "Đơn hàng này đã có yêu cầu đổi/trả đang xử lý hoặc đã hoàn tất.";
                return RedirectToAction("MyReturns");
            }

            PopulateCreateViewBag(order);
            return View();
        }

        // POST: Return/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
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
            try
            {
                var created = _returnService.CreateReturnRequest(
                    CurrentUserId,
                    orderId,
                    returnType,
                    reason,
                    description,
                    bankName,
                    bankAccount,
                    bankOwner,
                    exchangeRequest,
                    exchangeFromOrderDetailId,
                    exchangeQuantity,
                    exchangeTargetProductId,
                    exchangeTargetVariantId);

                TempData["SuccessMessage"] = string.Equals(created.ReturnType, "Exchange", StringComparison.OrdinalIgnoreCase)
                    ? "Đã gửi yêu cầu đổi sản phẩm. Vui lòng theo dõi hướng dẫn gửi hàng khi cửa hàng duyệt yêu cầu."
                    : "Đã gửi yêu cầu trả hàng & hoàn tiền. Vui lòng theo dõi hướng dẫn gửi hàng và hoàn tiền bên dưới.";

                return RedirectToAction("Details", new { id = created.Id });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                var order = _orderService.GetById(orderId);
                PopulateCreateViewBag(order);
                ViewBag.SelectedReturnType = returnType;
                ViewBag.EnteredReason = reason;
                ViewBag.EnteredDescription = description;
                ViewBag.EnteredBankName = bankName;
                ViewBag.EnteredBankAccount = bankAccount;
                ViewBag.EnteredBankOwner = bankOwner;
                ViewBag.EnteredExchangeRequest = exchangeRequest;
                ViewBag.EnteredExchangeFromOrderDetailId = exchangeFromOrderDetailId;
                ViewBag.EnteredExchangeQuantity = exchangeQuantity;
                ViewBag.EnteredExchangeTargetProductId = exchangeTargetProductId;
                ViewBag.EnteredExchangeTargetVariantId = exchangeTargetVariantId;
                return View();
            }
        }

        // POST: Return/SubmitCustomerInfo/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SubmitCustomerInfo(
            int id,
            string returnCarrier = null,
            string returnTrackingNumber = null,
            string bankName = null,
            string bankAccount = null,
            string bankOwner = null)
        {
            try
            {
                _returnService.SubmitCustomerReturnInfo(
                    id,
                    CurrentUserId,
                    returnCarrier,
                    returnTrackingNumber,
                    bankName,
                    bankAccount,
                    bankOwner);

                TempData["SuccessMessage"] = "Đã gửi thông tin cho cửa hàng. Quản trị viên sẽ kiểm tra và cập nhật xử lý cho bạn.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", new { id });
        }

        // POST: Return/ConfirmExchangeReceived/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmExchangeReceived(int id)
        {
            try
            {
                _returnService.ConfirmExchangeReceived(id, CurrentUserId);
                TempData["SuccessMessage"] = "Đã xác nhận nhận hàng đổi mới thành công. Yêu cầu đổi hàng đã hoàn tất!";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", new { id });
        }

        // POST: Return/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            try
            {
                _returnService.CancelByCustomer(id, CurrentUserId);
                TempData["SuccessMessage"] = "Đã hủy yêu cầu đổi/trả hàng.";
                return RedirectToAction("MyReturns");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Details", new { id });
            }
        }
    }
}
