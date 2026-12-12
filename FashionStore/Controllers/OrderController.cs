using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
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

        public OrderController(
            IOrderService orderService,
            ICartService cartService,
            ISePayService sePayService,
            ICouponService couponService,
            IAddressService addressService,
            IShipmentService shipmentService,
            IReturnService returnService,
            IRefundService refundService)
        {
            _orderService = orderService;
            _cartService = cartService;
            _sePayService = sePayService;
            _couponService = couponService;
            _addressService = addressService;
            _shipmentService = shipmentService;
            _returnService = returnService;
            _refundService = refundService;
        }

        private static bool TransferAvailable()
        {
            var settings = System.Configuration.ConfigurationManager.AppSettings;
            return settings["FashionStore:Production"] != "true" ||
                (!string.IsNullOrWhiteSpace(settings["SePay:BankCode"]) &&
                 !string.IsNullOrWhiteSpace(settings["SePay:AccountNumber"]) &&
                 !string.IsNullOrWhiteSpace(settings["SePay:WebhookApiKey"]));
        }

        // GET: Order/Checkout
        public ActionResult Checkout()
        {
            ViewBag.AllowTransfer = TransferAvailable();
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
                ShippingAddress = fullAddressText,
                PaymentMethod = "COD",
                Notes = ""
            };

            ViewBag.Addresses = addresses;
            ViewBag.Cart = cart;
            return View(model);
        }

        // POST: Order/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(CheckoutViewModel model)
        {
            var allowTransfer = TransferAvailable();
            ViewBag.AllowTransfer = allowTransfer;
            if (model != null && model.PaymentMethod != "COD" && !(allowTransfer && model.PaymentMethod == "SePay"))
                ModelState.AddModelError("PaymentMethod", "Vui lòng chọn phương thức thanh toán đang được hỗ trợ.");
            if (!ModelState.IsValid)
            {
                var userId = GetCurrentUserId();
                var cart = _cartService.GetCartViewModel(userId);
                ApplyCouponToCart(userId, cart);
                ViewBag.Addresses = _addressService.GetByUserId(userId).ToList();
                ViewBag.Cart = cart;
                return View(model);
            }
            
            var userId2 = GetCurrentUserId();
            var cart2 = _cartService.GetCartViewModel(userId2);
            ApplyCouponToCart(userId2, cart2);
            
            if (cart2 == null || !cart2.Items.Any())
            {
                ModelState.AddModelError("", "Giỏ hàng trống. Vui lòng thêm sản phẩm vào giỏ hàng trước khi đặt hàng.");
                ViewBag.Addresses = _addressService.GetByUserId(userId2).ToList();
                ViewBag.Cart = cart2;
                return View(model);
            }

            // Validate cart before creating order
            if (!_cartService.ValidateCart(userId2))
            {
                ModelState.AddModelError("", "Giỏ hàng có sản phẩm không hợp lệ hoặc đã hết hàng. Vui lòng kiểm tra lại giỏ hàng.");
                ViewBag.Addresses = _addressService.GetByUserId(userId2).ToList();
                ViewBag.Cart = cart2;
                return View(model);
            }
            
            // Create order
            var order = new Order
            {
                UserId = userId2,
                OrderDate = System.DateTime.Now,
                RecipientName = model.FullName,
                RecipientPhone = model.Phone,
                ShippingAddress = model.ShippingAddress,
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
            
            // Calculate shipping fee (free if total >= 500,000, otherwise 30,000)
            var subtotal = orderDetails.Sum(od => od.SubTotal);
            var shippingFee = subtotal >= 500000 ? 0 : 30000;
            order.ShippingFee = shippingFee;

            // Apply coupon/discount
            var couponCode = Session["CouponCode"] as string;
            decimal discount = 0;
            if (!string.IsNullOrWhiteSpace(couponCode) && _couponService != null)
            {
                if (_couponService.IsCouponApplicable(couponCode, subtotal, userId2))
                {
                    discount = _couponService.CalculateDiscount(couponCode, subtotal);
                    order.CouponCode = couponCode;
                    order.DiscountAmount = discount;
                }
                else
                {
                    Session.Remove("CouponCode");
                    Session.Remove("CouponDiscount");
                }
            }

            order.TotalAmount = Math.Max(0, subtotal - discount + shippingFee);
            
            try
            {
                _orderService.CreateOrder(order, orderDetails);

                // Ghi nhận sử dụng coupon
                if (discount > 0 && !string.IsNullOrWhiteSpace(order.CouponCode) && _couponService != null)
                {
                    var coupon = _couponService.GetByCode(order.CouponCode);
                    if (coupon != null)
                    {
                        _couponService.RecordUsage(coupon.Id, order.Id, userId2, discount);
                    }
                }

                // Clear coupon after order
                Session.Remove("CouponCode");
                Session.Remove("CouponDiscount");
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.Cart = cart2;
                return View(model);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Có lỗi xảy ra khi tạo đơn hàng: " + ex.Message);
                ViewBag.Cart = cart2;
                return View(model);
            }
            
            if (string.Equals(model.PaymentMethod, "SePay", StringComparison.OrdinalIgnoreCase))
            {
                // Không xóa giỏ ngay; SePayWebhook sẽ tự xóa giỏ khi chuyển khoản thành công
                return RedirectToAction("SePayQr", "Payment", new { orderId = order.Id });
            }

            // Clear cart for COD
            _cartService.ClearCart(userId2);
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

