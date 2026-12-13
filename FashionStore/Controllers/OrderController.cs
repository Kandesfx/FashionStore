using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Models.Shipping;
using FashionStore.Models.ViewModels;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    [AuthorizeRole("User", "Admin")]
    public class OrderController : Controller
    {
        private readonly IOrderService _orderService;
        private readonly ICartService _cartService;
        private readonly ISePayService _sePayService;
        private readonly ICouponService _couponService;
        private readonly IAddressService _addressService;
        private readonly IShipmentService _shipmentService;
        private readonly IReturnService _returnService;
        private readonly IRefundService _refundService;
        private readonly IShippingService _shippingService;
        private readonly IProductReviewService _reviewService;
        private readonly IPromotionService _promotionService;

        public OrderController(
            IOrderService orderService,
            ICartService cartService,
            ISePayService sePayService,
            ICouponService couponService,
            IAddressService addressService,
            IShipmentService shipmentService,
            IReturnService returnService,
            IRefundService refundService,
            IShippingService shippingService,
            IProductReviewService reviewService,
            IPromotionService promotionService)
        {
            _orderService = orderService;
            _cartService = cartService;
            _sePayService = sePayService;
            _couponService = couponService;
            _addressService = addressService;
            _shipmentService = shipmentService;
            _returnService = returnService;
            _refundService = refundService;
            _shippingService = shippingService;
            _reviewService = reviewService;
            _promotionService = promotionService;
        }

        private static bool TransferAvailable()
        {
            var settings = System.Configuration.ConfigurationManager.AppSettings;
            return settings["FashionStore:Production"] != "true" ||
                (!string.IsNullOrWhiteSpace(settings["SePay:BankCode"]) &&
                 !string.IsNullOrWhiteSpace(settings["SePay:AccountNumber"]) &&
                 !string.IsNullOrWhiteSpace(settings["SePay:WebhookApiKey"]));
        }

        private void PopulateCheckoutViewBags(int userId, CartViewModel cart, CheckoutViewModel model)
        {
            ViewBag.AllowTransfer = TransferAvailable();
            ViewBag.Addresses = _addressService.GetByUserId(userId).ToList();
            ViewBag.Cart = cart;
            ViewBag.ShippingStatus = _shippingService.GetProviderStatus();

            var deliveryMode = string.Equals(model?.DeliveryMode, "express", StringComparison.OrdinalIgnoreCase)
                ? "express"
                : "standard";
            var totalQty = cart != null ? cart.TotalItems : 0;
            var subtotal = cart != null ? cart.TotalAmount : 0m;

            var initialShipping = _shippingService.CalculateShippingFee(new ShippingFeeRequest
            {
                ToProvinceId = model?.ProvinceId,
                ToProvinceName = model?.ProvinceName,
                ToDistrictId = model?.DistrictId,
                ToDistrictName = model?.DistrictName,
                ToWardCode = model?.WardCode,
                ToWardName = model?.WardName,
                DeliveryMode = deliveryMode,
                TotalQuantity = totalQty,
                OrderSubtotal = subtotal
            });

            if (cart != null && cart.Items != null && cart.Items.Any() && _promotionService != null)
            {
                var eval = _promotionService.EvaluateCartPromotions(cart.Items, initialShipping.Fee);
                cart.AppliedPromotionId = eval.BestProductPromotionId;
                cart.AppliedPromotionName = eval.BestProductPromotionName;
                cart.AppliedPromotionType = eval.BestProductPromotionType;
                cart.AppliedPromotionSummary = eval.BestProductPromotionSummary;
                cart.PromotionDiscountAmount = eval.ProductDiscountAmount;
                cart.PromotionShippingDiscount = eval.ShippingDiscountAmount;
                cart.PromotionFreeUnits = eval.FreeUnits;
                cart.PromotionHint = eval.HintMessage;
                cart.AppliedPromotions = eval.Details;
                var effShip = Math.Max(0m, initialShipping.Fee - eval.ShippingDiscountAmount);
                var totDisc = Math.Min(cart.TotalAmount, cart.DiscountAmount + eval.ProductDiscountAmount);
                cart.GrandTotal = Math.Max(0m, cart.TotalAmount - totDisc + effShip);
            }

            ViewBag.InitialShipping = initialShipping;
        }

        // GET: Order/Checkout
        public ActionResult Checkout()
        {
            var userId = GetCurrentUserId();
            var cart = _cartService.GetCartViewModel(userId);
            ApplyCouponToCart(userId, cart);

            if (cart == null || !cart.Items.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            var addresses = _addressService.GetByUserId(userId).ToList();
            var defaultAddr = addresses.FirstOrDefault(a => a.IsDefault) ?? addresses.FirstOrDefault();

            var fullAddressText = defaultAddr == null
                ? ""
                : string.Join(", ", new[] { defaultAddr.StreetAddress, defaultAddr.Ward, defaultAddr.District, defaultAddr.Province }.Where(s => !string.IsNullOrWhiteSpace(s)));

            var model = new CheckoutViewModel
            {
                FullName = defaultAddr != null ? defaultAddr.RecipientName : (Session["FullName"]?.ToString() ?? ""),
                Phone = defaultAddr != null ? defaultAddr.Phone : "",
                StreetAddress = defaultAddr != null ? defaultAddr.StreetAddress : "",
                WardName = defaultAddr != null ? defaultAddr.Ward : "",
                DistrictName = defaultAddr != null ? defaultAddr.District : "",
                ProvinceName = defaultAddr != null ? defaultAddr.Province : "",
                ShippingAddress = fullAddressText,
                DeliveryMode = "standard",
                PaymentMethod = "COD",
                Notes = ""
            };

            PopulateCheckoutViewBags(userId, cart, model);
            return View(model);
        }

        // POST: Order/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(CheckoutViewModel model)
        {
            var allowTransfer = TransferAvailable();
            var userId = GetCurrentUserId();

            if (model != null)
            {
                model.DeliveryMode = string.Equals(model.DeliveryMode, "express", StringComparison.OrdinalIgnoreCase)
                    ? "express"
                    : "standard";

                if (model.PaymentMethod != "COD" && !(allowTransfer && model.PaymentMethod == "SePay"))
                {
                    ModelState.AddModelError("PaymentMethod", "Vui lòng chọn phương thức thanh toán đang được hỗ trợ.");
                }
            }

            if (!ModelState.IsValid)
            {
                var cart = _cartService.GetCartViewModel(userId);
                ApplyCouponToCart(userId, cart);
                PopulateCheckoutViewBags(userId, cart, model);
                return View(model);
            }

            var cart2 = _cartService.GetCartViewModel(userId);
            ApplyCouponToCart(userId, cart2);

            if (cart2 == null || !cart2.Items.Any())
            {
                ModelState.AddModelError("", "Giỏ hàng trống. Vui lòng thêm sản phẩm vào giỏ hàng trước khi đặt hàng.");
                PopulateCheckoutViewBags(userId, cart2, model);
                return View(model);
            }

            // Validate cart before creating order
            if (!_cartService.ValidateCart(userId))
            {
                ModelState.AddModelError("", "Giỏ hàng có sản phẩm không hợp lệ hoặc đã hết hàng. Vui lòng kiểm tra lại giỏ hàng.");
                PopulateCheckoutViewBags(userId, cart2, model);
                return View(model);
            }

            var composedAddress = string.Join(", ", new[]
            {
                model.StreetAddress?.Trim(),
                model.WardName?.Trim(),
                model.DistrictName?.Trim(),
                model.ProvinceName?.Trim()
            }.Where(s => !string.IsNullOrWhiteSpace(s)));

            var finalShippingAddress = !string.IsNullOrWhiteSpace(composedAddress)
                ? composedAddress
                : model.ShippingAddress;

            // Create order
            var order = new Order
            {
                UserId = userId,
                OrderDate = System.DateTime.Now,
                RecipientName = model.FullName,
                RecipientPhone = model.Phone,
                ShippingAddress = finalShippingAddress,
                PaymentMethod = model.PaymentMethod,
                Notes = model.Notes,
                Status = "Pending"
            };

            var orderDetails = cart2.Items.Select(ci => new OrderDetail
            {
                ProductId = ci.ProductId,
                ProductVariantId = ci.ProductVariantId,
                Size = ci.Size,
                Color = ci.Color,
                Quantity = ci.Quantity,
                UnitPrice = ci.Quantity > 0 ? ci.SubTotal / ci.Quantity : ci.FinalPrice,
                SubTotal = ci.SubTotal
            }).ToList();

            // Server-side dynamic shipping fee calculation (never trust client fee)
            var subtotal = orderDetails.Sum(od => od.SubTotal);
            var totalQuantity = orderDetails.Sum(od => od.Quantity);
            var shippingResult = _shippingService.CalculateShippingFee(new ShippingFeeRequest
            {
                ToProvinceId = model.ProvinceId,
                ToProvinceName = model.ProvinceName,
                ToDistrictId = model.DistrictId,
                ToDistrictName = model.DistrictName,
                ToWardCode = model.WardCode,
                ToWardName = model.WardName,
                DeliveryMode = model.DeliveryMode,
                TotalQuantity = totalQuantity,
                OrderSubtotal = subtotal
            });
            var shippingFee = shippingResult.Fee;

            // Apply coupon/discount
            var couponCode = Session["CouponCode"] as string;
            decimal discount = 0;
            if (!string.IsNullOrWhiteSpace(couponCode) && _couponService != null)
            {
                if (_couponService.IsCouponApplicable(couponCode, subtotal, userId))
                {
                    discount = _couponService.CalculateDiscount(couponCode, subtotal);
                    order.CouponCode = couponCode;
                }
                else
                {
                    Session.Remove("CouponCode");
                    Session.Remove("CouponDiscount");
                }
            }

            // Apply automatic Promotion (BuyXGetY, Percentage, FixedAmount, FreeShipping)
            var promoEval = _promotionService != null
                ? _promotionService.EvaluateCartPromotions(cart2.Items, shippingFee)
                : new PromotionEvaluationResult();

            decimal effectiveShippingFee = Math.Max(0m, shippingFee - promoEval.ShippingDiscountAmount);
            decimal totalDiscount = Math.Min(subtotal, discount + promoEval.ProductDiscountAmount);

            order.ShippingFee = effectiveShippingFee;
            order.DiscountAmount = totalDiscount;
            order.TotalAmount = Math.Max(0, subtotal - totalDiscount + effectiveShippingFee);

            if (promoEval.Details != null && promoEval.Details.Any())
            {
                var promoSummaryNotes = string.Join("; ", promoEval.Details.Select(d => $"{d.Name} ({d.Summary})"));
                order.Notes = string.IsNullOrWhiteSpace(order.Notes)
                    ? $"[Khuyến mãi tự động: {promoSummaryNotes}]"
                    : order.Notes.Trim() + $" | [Khuyến mãi tự động: {promoSummaryNotes}]";
            }

            try
            {
                _orderService.CreateOrder(order, orderDetails);

                // Ghi nhận sử dụng coupon
                if (discount > 0 && !string.IsNullOrWhiteSpace(order.CouponCode) && _couponService != null)
                {
                    var coupon = _couponService.GetByCode(order.CouponCode);
                    if (coupon != null)
                    {
                        _couponService.RecordUsage(coupon.Id, order.Id, userId, discount);
                    }
                }

                // Ghi nhận lượt sử dụng khuyến mãi tự động
                if (_promotionService != null)
                {
                    if (promoEval.BestProductPromotionId.HasValue && promoEval.ProductDiscountAmount > 0)
                    {
                        _promotionService.RecordUsage(promoEval.BestProductPromotionId.Value);
                    }
                    if (promoEval.BestShippingPromotionId.HasValue &&
                        promoEval.ShippingDiscountAmount > 0 &&
                        promoEval.BestShippingPromotionId != promoEval.BestProductPromotionId)
                    {
                        _promotionService.RecordUsage(promoEval.BestShippingPromotionId.Value);
                    }
                }

                // Clear coupon after order
                Session.Remove("CouponCode");
                Session.Remove("CouponDiscount");
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                PopulateCheckoutViewBags(userId, cart2, model);
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra khi tạo đơn hàng: " + ex.Message);
                PopulateCheckoutViewBags(userId, cart2, model);
                return View(model);
            }

            if (string.Equals(model.PaymentMethod, "SePay", StringComparison.OrdinalIgnoreCase))
            {
                // Không xóa giỏ ngay; SePayWebhook sẽ tự xóa giỏ khi chuyển khoản thành công
                return RedirectToAction("SePayQr", "Payment", new { orderId = order.Id });
            }

            // Clear cart for COD
            _cartService.ClearCart(userId);
            return RedirectToAction("Confirmation", new { orderId = order.Id });
        }

        // GET: Order/Confirmation
        public ActionResult Confirmation(int orderId)
        {
            var userId = GetCurrentUserId();
            var order = _orderService.GetById(orderId);
            
            if (order == null || order.UserId != userId)
            {
                return HttpNotFound();
            }

            return View(order);
        }

        // GET: Order/MyOrders
        public ActionResult MyOrders(string status = null)
        {
            var userId = GetCurrentUserId();
            var orders = _orderService.GetOrdersByUser(userId);
            
            // Filter by status if provided
            if (!string.IsNullOrEmpty(status))
            {
                orders = orders.Where(o => o.Status != null && o.Status.Equals(status, StringComparison.OrdinalIgnoreCase));
            }
            
            ViewBag.CurrentStatus = status;
            return View(orders);
        }

        // GET: Order/Details/5
        public ActionResult Details(int id)
        {
            var userId = GetCurrentUserId();
            var order = _orderService.GetById(id);
            
            if (order == null || (order.UserId != userId && Session["Role"]?.ToString() != "Admin"))
            {
                return HttpNotFound();
            }

            ViewBag.Shipments = _shipmentService.GetByOrderId(id).ToList();
            if (order.UserId == userId && order.Status == "Delivered")
            {
                ViewBag.ReviewedProductIds = new System.Collections.Generic.HashSet<int>(
                    _reviewService.GetUserReviews(userId).Select(r => r.ProductId));
            }
            ViewBag.Returns = _returnService.GetByOrderId(id).ToList();
            ViewBag.Refunds = _refundService.GetByOrderId(id).ToList();
            return View(order);
        }

        // GET: Order/CheckStatus/{orderId}
        [HttpGet]
        public JsonResult CheckStatus(int orderId)
        {
            var userId = GetCurrentUserId();
            var order = _orderService.GetById(orderId);
            
            if (order == null || order.UserId != userId)
            {
                return Json(new { success = false, message = "Không tìm thấy đơn hàng" }, JsonRequestBehavior.AllowGet);
            }

            return Json(new 
            { 
                success = true, 
                orderId = order.Id,
                status = order.Status,
                isPaid = order.Status == "Paid"
            }, JsonRequestBehavior.AllowGet);
        }

        // GET: Order/EditShippingAddress/5
        public ActionResult EditShippingAddress(int id)
        {
            var userId = GetCurrentUserId();
            var order = _orderService.GetById(id);
            
            if (order == null || order.UserId != userId)
            {
                return HttpNotFound();
            }

            if (order.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Chỉ có thể sửa địa chỉ khi đơn hàng đang ở trạng thái Pending";
                return RedirectToAction("Details", new { id = id });
            }

            ViewBag.OrderId = order.Id;
            ViewBag.CurrentAddress = order.ShippingAddress;
            return View();
        }

        // POST: Order/UpdateShippingAddress
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult UpdateShippingAddress(int orderId, string shippingAddress)
        {
            var userId = GetCurrentUserId();
            var order = _orderService.GetById(orderId);
            
            if (order == null || order.UserId != userId)
            {
                return HttpNotFound();
            }

            if (order.Status != "Pending")
            {
                TempData["ErrorMessage"] = "Chỉ có thể sửa địa chỉ khi đơn hàng đang ở trạng thái Pending";
                return RedirectToAction("Details", new { id = orderId });
            }

            if (string.IsNullOrWhiteSpace(shippingAddress))
            {
                TempData["ErrorMessage"] = "Địa chỉ giao hàng không được để trống";
                ViewBag.OrderId = orderId;
                ViewBag.CurrentAddress = order.ShippingAddress;
                return View("EditShippingAddress");
            }

            try
            {
                _orderService.UpdateShippingAddress(orderId, shippingAddress);
                TempData["SuccessMessage"] = "Đã cập nhật địa chỉ giao hàng thành công";
                return RedirectToAction("Details", new { id = orderId });
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                ViewBag.OrderId = orderId;
                ViewBag.CurrentAddress = order.ShippingAddress;
                return View("EditShippingAddress");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi cập nhật địa chỉ: " + ex.Message;
                ViewBag.OrderId = orderId;
                ViewBag.CurrentAddress = order.ShippingAddress;
                return View("EditShippingAddress");
            }
        }

        // POST: Order/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            var userId = GetCurrentUserId();
            var order = _orderService.GetById(id);
            
            if (order == null || order.UserId != userId)
            {
                return HttpNotFound();
            }

            try
            {
                _orderService.CancelOrder(id);
                TempData["SuccessMessage"] = "Đã hủy đơn hàng thành công. Tồn kho sản phẩm đã được cập nhật.";
                return RedirectToAction("Details", new { id = id });
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Details", new { id = id });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi hủy đơn hàng: " + ex.Message;
                return RedirectToAction("Details", new { id = id });
            }
        }

        // POST: Order/ConfirmReceived/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmReceived(int id, string returnUrl = null)
        {
            var userId = GetCurrentUserId();
            try
            {
                _orderService.ConfirmOrderReceived(id, userId);
                TempData["SuccessMessage"] = "Đã xác nhận nhận hàng thành công! Cảm ơn bạn đã mua sắm tại FashionStore.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            if (string.Equals(returnUrl, "MyOrders", StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction("MyOrders");
            }
            return RedirectToAction("Details", new { id = id });
        }

        private int GetCurrentUserId()
        {
            return Session["UserId"] != null ? (int)Session["UserId"] : 0;
        }

        private void ApplyCouponToCart(int userId, CartViewModel cartViewModel)
        {
            var sessionCode = Session["CouponCode"] as string;
            if (!_cartService.ApplyCouponToCart(userId, cartViewModel, sessionCode) && !string.IsNullOrWhiteSpace(sessionCode))
            {
                Session.Remove("CouponCode");
                Session.Remove("CouponDiscount");
            }
        }
    }
}

