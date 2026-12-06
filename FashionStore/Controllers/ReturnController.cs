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

        // GET: Return/Create?orderId=5
        public ActionResult Create(int orderId)
        {
            var order = _orderService.GetById(orderId);
            if (order == null || order.UserId != CurrentUserId)
                return HttpNotFound();

            ViewBag.Order = order;
            return View();
        }

        // POST: Return/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(int orderId, string returnType, string reason, string description)
        {
            try
            {
                _returnService.CreateReturnRequest(CurrentUserId, orderId, returnType, reason, description);
                TempData["SuccessMessage"] = "Đã gửi yêu cầu đổi/trả hàng. Cửa hàng sẽ xử lý sớm nhất.";
                return RedirectToAction("MyReturns");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                ViewBag.Order = _orderService.GetById(orderId);
                return View();
            }
        }
    }
}
