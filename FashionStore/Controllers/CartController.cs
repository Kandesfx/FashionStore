using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Models.ViewModels;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    public class CartController : Controller
    {
        public const string GuestCartSessionKey = "GuestCart";

        private readonly ICartService _cartService;
        private readonly IProductService _productService;
        private readonly IProductVariantService _productVariantService;
        private readonly ICouponService _couponService;
        private readonly IPromotionService _promotionService;

        public CartController(
            ICartService cartService,
            IProductService productService,
            IProductVariantService productVariantService,
            ICouponService couponService,
            IPromotionService promotionService)
        {
            _cartService = cartService;
            _productService = productService;
            _productVariantService = productVariantService;
            _couponService = couponService;
            _promotionService = promotionService;
        }

        // GET: Cart
        public ActionResult Index()
        {
            var userId = GetCurrentUserId();
            var cartViewModel = userId > 0
                ? _cartService.GetCartViewModel(userId)
                : BuildGuestCartViewModel();

            if (userId > 0)
            {
                // Áp dụng mã giảm giá (nếu có) cho người dùng đã đăng nhập
                ApplyCouponToCart(userId, cartViewModel);
            }

            ApplyPromotionsToCart(cartViewModel);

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
                if (quantity <= 0)
                {
                    return Json(new { success = false, message = "Số lượng phải lớn hơn 0." });
                }

                var userId = GetCurrentUserId();
                if (userId == 0)
                {
                    var guestCount = AddToGuestCart(productId, quantity, productVariantId);
                    return Json(new { success = true, message = "Đã thêm vào giỏ hàng (Session)", cartCount = guestCount });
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
                    UpdateGuestCartItem(cartItemId, quantity);
                    var guestCart = BuildGuestCartViewModel();
                    return Json(new { success = true, totalAmount = guestCart.TotalAmount, cartCount = guestCart.TotalItems });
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
                    RemoveGuestCartItem(cartItemId);
                    var guestCart = BuildGuestCartViewModel();
                    return Json(new { success = true, totalAmount = guestCart.TotalAmount, cartCount = guestCart.TotalItems });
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
            var count = userId > 0
                ? _cartService.GetCartItemCount(userId)
                : GetGuestCartItems().Sum(i => i.Quantity);
            return Json(new { count = count }, JsonRequestBehavior.AllowGet);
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

        private void ApplyPromotionsToCart(CartViewModel cartViewModel)
        {
            if (_promotionService == null || cartViewModel == null || cartViewModel.Items == null || !cartViewModel.Items.Any())
            {
                return;
            }

            var eval = _promotionService.EvaluateCartPromotions(cartViewModel.Items, cartViewModel.ShippingFee);
            cartViewModel.AppliedPromotionId = eval.BestProductPromotionId;
            cartViewModel.AppliedPromotionName = eval.BestProductPromotionName;
            cartViewModel.AppliedPromotionType = eval.BestProductPromotionType;
            cartViewModel.AppliedPromotionSummary = eval.BestProductPromotionSummary;
            cartViewModel.PromotionDiscountAmount = eval.ProductDiscountAmount;
            cartViewModel.PromotionShippingDiscount = eval.ShippingDiscountAmount;
            cartViewModel.PromotionFreeUnits = eval.FreeUnits;
            cartViewModel.PromotionHint = eval.HintMessage;
            cartViewModel.AppliedPromotions = eval.Details;

            var effectiveShipping = Math.Max(0m, cartViewModel.ShippingFee - cartViewModel.PromotionShippingDiscount);
            var totalDiscount = Math.Min(cartViewModel.TotalAmount, cartViewModel.DiscountAmount + cartViewModel.PromotionDiscountAmount);
            cartViewModel.GrandTotal = Math.Max(0m, cartViewModel.TotalAmount - totalDiscount + effectiveShipping);
        }

        private List<CartItemViewModel> GetGuestCartItems()
        {
            var items = Session[GuestCartSessionKey] as List<CartItemViewModel>;
            if (items == null)
            {
                items = new List<CartItemViewModel>();
                Session[GuestCartSessionKey] = items;
            }
            return items;
        }

        private CartViewModel BuildGuestCartViewModel()
        {
            var items = GetGuestCartItems();
            foreach (var item in items)
            {
                item.SubTotal = item.FinalPrice * item.Quantity;
            }

            var totalAmount = items.Sum(i => i.SubTotal);
            var totalItems = items.Sum(i => i.Quantity);
            var shippingFee = 0m;

            return new CartViewModel
            {
                CartId = 0,
                Items = items,
                TotalAmount = totalAmount,
                TotalItems = totalItems,
                ShippingFee = shippingFee,
                DiscountAmount = 0m,
                CouponCode = null,
                GrandTotal = totalAmount + shippingFee
            };
        }

        private int AddToGuestCart(int productId, int quantity, int? productVariantId)
        {
            var product = _productService.GetById(productId);
            if (product == null || !product.IsActive)
            {
                throw new InvalidOperationException("Sản phẩm không tồn tại hoặc đã ngừng kinh doanh.");
            }

            string size = null;
            string color = null;
            string imageUrl = product.ImageUrl;
            decimal unitPrice = product.Price;
            decimal? discountPrice = product.DiscountPrice;
            int availableStock = product.Stock;

            if (productVariantId.HasValue)
            {
                var variant = _productVariantService.GetByProductId(productId)
                    .FirstOrDefault(v => v.Id == productVariantId.Value);
                if (variant == null || !variant.IsActive)
                {
                    throw new InvalidOperationException("Biến thể sản phẩm không hợp lệ.");
                }

                size = variant.Size;
                color = variant.Color;
                availableStock = variant.Stock;
                if (!string.IsNullOrWhiteSpace(variant.ImageUrl))
                {
                    imageUrl = variant.ImageUrl;
                }
                if (variant.Price.HasValue)
                {
                    unitPrice = variant.Price.Value;
                    discountPrice = null;
                }
            }

            var items = GetGuestCartItems();
            var existing = items.FirstOrDefault(i => i.ProductId == productId && i.ProductVariantId == productVariantId);
            var newQuantity = (existing?.Quantity ?? 0) + quantity;

            if (availableStock < newQuantity)
            {
                throw new InvalidOperationException($"Số lượng tồn kho không đủ (còn {availableStock} sản phẩm).");
            }

            if (existing != null)
            {
                existing.Quantity = newQuantity;
                existing.Stock = availableStock;
                existing.SubTotal = existing.FinalPrice * existing.Quantity;
            }
            else
            {
                var nextId = items.Any() ? items.Max(i => i.Id) + 1 : 1;
                var newItem = new CartItemViewModel
                {
                    Id = nextId,
                    ProductId = product.Id,
                    ProductName = product.ProductName,
                    ImageUrl = imageUrl,
                    Price = unitPrice,
                    DiscountPrice = discountPrice,
                    Quantity = quantity,
                    Stock = availableStock,
                    ProductVariantId = productVariantId,
                    Size = size,
                    Color = color
                };
                newItem.SubTotal = newItem.FinalPrice * newItem.Quantity;
                items.Add(newItem);
            }

            Session[GuestCartSessionKey] = items;
            return items.Sum(i => i.Quantity);
        }

        private void UpdateGuestCartItem(int cartItemId, int quantity)
        {
            var items = GetGuestCartItems();
            var existing = items.FirstOrDefault(i => i.Id == cartItemId);
            if (existing == null)
            {
                throw new InvalidOperationException("Sản phẩm không tồn tại trong giỏ hàng.");
            }

            if (quantity <= 0)
            {
                items.Remove(existing);
            }
            else
            {
                int availableStock = existing.Stock;
                if (existing.ProductVariantId.HasValue)
                {
                    var variant = _productVariantService.GetByProductId(existing.ProductId)
                        .FirstOrDefault(v => v.Id == existing.ProductVariantId.Value);
                    if (variant != null) availableStock = variant.Stock;
                }
                else
                {
                    var product = _productService.GetById(existing.ProductId);
                    if (product != null) availableStock = product.Stock;
                }

                if (availableStock < quantity)
                {
                    throw new InvalidOperationException($"Số lượng tồn kho không đủ (còn {availableStock} sản phẩm).");
                }

                existing.Quantity = quantity;
                existing.Stock = availableStock;
                existing.SubTotal = existing.FinalPrice * quantity;
            }

            Session[GuestCartSessionKey] = items;
        }

        private void RemoveGuestCartItem(int cartItemId)
        {
            var items = GetGuestCartItems();
            var existing = items.FirstOrDefault(i => i.Id == cartItemId);
            if (existing != null)
            {
                items.Remove(existing);
                Session[GuestCartSessionKey] = items;
            }
        }
    }
}

