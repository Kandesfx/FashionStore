using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    public class WishlistController : Controller
    {
        private readonly IWishlistService _wishlistService;

        public WishlistController(IWishlistService wishlistService)
        {
            _wishlistService = wishlistService;
        }

        // GET: Wishlist
        [AuthorizeRole("User", "Admin")]
        public ActionResult Index()
        {
            var userId = (int)Session["UserId"];
            var items = _wishlistService.GetUserWishlist(userId).ToList();
            return View(items);
        }

        // POST: Wishlist/Toggle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Toggle(int productId)
        {
            try
            {
                if (Session["UserId"] == null)
                {
                    return Json(new
                    {
                        success = false,
                        requireLogin = true,
                        message = "Vui lòng đăng nhập để lưu sản phẩm yêu thích."
                    });
                }

                var userId = (int)Session["UserId"];
                bool isInWishlist = _wishlistService.ToggleWishlist(userId, productId);
                int wishlistCount = _wishlistService.GetWishlistCount(userId);

                return Json(new
                {
                    success = true,
                    isInWishlist = isInWishlist,
                    wishlistCount = wishlistCount,
                    message = isInWishlist ? "Đã thêm vào danh sách yêu thích" : "Đã xóa khỏi danh sách yêu thích"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
