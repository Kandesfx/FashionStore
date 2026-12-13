using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Shipping;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    public class ShippingController : Controller
    {
        private readonly IShippingService _shippingService;
        private readonly ICartService _cartService;
        private readonly IPromotionService _promotionService;

        public ShippingController(IShippingService shippingService, ICartService cartService, IPromotionService promotionService)
        {
            _shippingService = shippingService;
            _cartService = cartService;
            _promotionService = promotionService;
        }

        // GET: Shipping/Provinces
        [HttpGet]
        [AllowAnonymous]
        public JsonResult Provinces()
        {
            var status = _shippingService.GetProviderStatus();
            var provinces = _shippingService.GetProvinces();
            return Json(new
            {
                success = true,
                source = status.DataSource,
                isGhnConfigured = status.IsGhnConfigured,
                origin = status.OriginLabel,
                data = provinces
            }, JsonRequestBehavior.AllowGet);
        }

        // GET: Shipping/Districts?provinceId=79
        [HttpGet]
        [AllowAnonymous]
        public JsonResult Districts(int provinceId)
        {
            var districts = _shippingService.GetDistricts(provinceId);
            return Json(new
            {
                success = true,
                data = districts
            }, JsonRequestBehavior.AllowGet);
        }

        // GET: Shipping/Wards?districtId=767
        [HttpGet]
        [AllowAnonymous]
        public JsonResult Wards(int districtId)
        {
            var wards = _shippingService.GetWards(districtId);
            return Json(new
            {
                success = true,
                data = wards
            }, JsonRequestBehavior.AllowGet);
        }

        // POST: Shipping/CalculateFee
        [HttpPost]
        [AuthorizeRole("User", "Admin")]
        [ValidateAntiForgeryToken]
        public JsonResult CalculateFee(
            int? toProvinceId,
            string toProvinceName,
            int? toDistrictId,
            string toDistrictName,
            string toWardCode,
            string toWardName,
            string deliveryMode = "standard")
        {
            var userId = Session["UserId"] != null ? (int)Session["UserId"] : 0;
            if (userId <= 0)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập để tính phí vận chuyển." });
            }

            var cart = _cartService.GetCartViewModel(userId);
            if (cart == null || cart.Items == null || !cart.Items.Any())
            {
                return Json(new { success = false, message = "Giỏ hàng trống." });
            }

            var sessionCode = Session["CouponCode"] as string;
            if (!_cartService.ApplyCouponToCart(userId, cart, sessionCode) && !string.IsNullOrWhiteSpace(sessionCode))
            {
                Session.Remove("CouponCode");
                Session.Remove("CouponDiscount");
            }

            var normalizedMode = string.Equals(deliveryMode, "express", StringComparison.OrdinalIgnoreCase)
                ? "express"
                : "standard";

            var result = _shippingService.CalculateShippingFee(new ShippingFeeRequest
            {
                ToProvinceId = toProvinceId,
                ToProvinceName = toProvinceName,
                ToDistrictId = toDistrictId,
                ToDistrictName = toDistrictName,
                ToWardCode = toWardCode,
                ToWardName = toWardName,
                DeliveryMode = normalizedMode,
                TotalQuantity = cart.TotalItems,
                OrderSubtotal = cart.TotalAmount
            });

            var promoEval = _promotionService != null
                ? _promotionService.EvaluateCartPromotions(cart.Items, result.Fee)
                : new FashionStore.Models.ViewModels.PromotionEvaluationResult();

            var effectiveShippingFee = Math.Max(0m, result.Fee - promoEval.ShippingDiscountAmount);
            var totalDiscount = Math.Min(cart.TotalAmount, cart.DiscountAmount + promoEval.ProductDiscountAmount);
            var grandTotal = Math.Max(0m, cart.TotalAmount - totalDiscount + effectiveShippingFee);

            return Json(new
            {
                success = true,
                shippingFee = effectiveShippingFee,
                rawShippingFee = result.Fee,
                shippingDiscount = promoEval.ShippingDiscountAmount,
                subtotal = cart.TotalAmount,
                discountAmount = cart.DiscountAmount,
                promotionDiscount = promoEval.ProductDiscountAmount,
                promotionName = promoEval.BestProductPromotionName,
                shippingPromotionName = promoEval.BestShippingPromotionName,
                couponCode = cart.CouponCode,
                grandTotal = grandTotal,
                weightGrams = result.WeightGrams,
                provider = result.Provider,
                serviceName = result.ServiceName,
                estimatedDelivery = result.ServiceName != null && promoEval.ShippingDiscountAmount > 0
                    ? result.EstimatedDeliveryText + " • " + (promoEval.BestShippingPromotionName ?? "Miễn phí vận chuyển")
                    : result.EstimatedDeliveryText,
                isFallback = result.IsFallback,
                note = result.Note
            });
        }
    }
}
