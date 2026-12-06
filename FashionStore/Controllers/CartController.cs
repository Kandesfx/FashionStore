using System;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;
        private readonly IProductService _productService;
        private readonly ICouponService _couponService;

        public CartController(ICartService cartService, IProductService productService, ICouponService couponService)
        {
            _cartService = cartService;
            _productService = productService;
            _couponService = couponService;
        }

        // GET: Cart
        public ActionResult Index()
        {
            var userId = GetCurrentUserId();
            var cartViewModel = _cartService.GetCartViewModel(userId);

            // Áp dụng mã giảm giá (nếu có)
            ApplyCouponToCart(userId, cartViewModel);

            // Pass to ViewBag for compatibility with existing view
            ViewBag.CartItems = cartViewModel.Items;
            ViewBag.TotalAmount = cartViewModel.TotalAmount;
            ViewBag.TotalItems = cartViewModel.TotalItems;
            ViewBag.CartId = cartViewModel.CartId;
            
            return View(cartViewModel);
        }

        // POST: Cart/AddToCart
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public JsonResult AddToCart(int productId, int quantity = 1, int? productVariantId = null)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == 0)
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập để thêm sản phẩm vào giỏ hàng." });
                }
                
                _cartService.AddToCart(userId, productId, quantity, productVariantId);
                
                var cartCount = _cartService.GetCartItemCount(userId);
                return Json(new { success = true, message = "Đã thêm vào giỏ hàng", cartCount = cartCount });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Cart/UpdateCartItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult UpdateCartItem(int cartItemId, int quantity)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == 0)
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập để cập nhật giỏ hàng." });
                }

                _cartService.UpdateCartItem(userId, cartItemId, quantity);
                var cartViewModel = _cartService.GetCartViewModel(userId);
                return Json(new { success = true, totalAmount = cartViewModel.TotalAmount });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: Cart/RemoveCartItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult RemoveCartItem(int cartItemId)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == 0)
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập để xóa sản phẩm khỏi giỏ hàng." });
                }

                _cartService.RemoveCartItem(userId, cartItemId);
                var cartViewModel = _cartService.GetCartViewModel(userId);
                return Json(new { success = true, totalAmount = cartViewModel.TotalAmount, cartCount = cartViewModel.TotalItems });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ApplyCoupon(string couponCode)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == 0)
                {
                    return Json(new { success = false, message = "Vui lòng đăng nhập để áp dụng mã giảm giá." });
                }

                if (string.IsNullOrWhiteSpace(couponCode))
                {
                    return Json(new { success = false, message = "Vui lòng nhập mã giảm giá." });
                }

                var cart = _cartService.GetCartViewModel(userId);
                if (cart == null || cart.TotalAmount <= 0)
                {
                    return Json(new { success = false, message = "Giỏ hàng trống." });
                }

                var code = couponCode.Trim().ToUpper();

                if (!_couponService.IsCouponApplicable(code, cart.TotalAmount, userId))
                {
                    return Json(new { success = false, message = "Mã giảm giá không hợp lệ hoặc không đáp ứng điều kiện áp dụng." });
                }

                var discount = _couponService.CalculateDiscount(code, cart.TotalAmount);
                Session["CouponCode"] = code;
                Session["CouponDiscount"] = discount;

                return Json(new { success = true, discount });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Cart/GetCartCount
        [HttpGet]
        public JsonResult GetCartCount()
        {
            var userId = GetCurrentUserId();
            var count = _cartService.GetCartItemCount(userId);
            return Json(new { count = count }, JsonRequestBehavior.AllowGet);
        }

        private int GetCurrentUserId()
        {
            return Session["UserId"] != null ? (int)Session["UserId"] : 0;
        }

        private void ApplyCouponToCart(int userId, Models.ViewModels.CartViewModel cartViewModel)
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

