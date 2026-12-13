using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminPromotionController : Controller
    {
        private readonly IPromotionService _promotionService;
        private readonly ICategoryService _categoryService;
        private readonly IBrandService _brandService;
        private readonly IProductService _productService;
        private readonly IAuditLogService _auditLogService;

        public AdminPromotionController(
            IPromotionService promotionService,
            ICategoryService categoryService,
            IBrandService brandService,
            IProductService productService,
            IAuditLogService auditLogService)
        {
            _promotionService = promotionService;
            _categoryService = categoryService;
            _brandService = brandService;
            _productService = productService;
            _auditLogService = auditLogService;
        }

        private void PopulateTargetOptions(int? promotionId = null)
        {
            ViewBag.Categories = _categoryService.GetActiveCategories().OrderBy(c => c.CategoryName).ToList();
            ViewBag.Brands = _brandService.GetActiveBrands().OrderBy(b => b.BrandName).ToList();
            ViewBag.Products = _productService.GetActiveProducts().OrderBy(p => p.ProductName).ToList();

            var selectedTargetType = "All";
            var selectedTargetIds = new List<int>();
            if (promotionId.HasValue)
            {
                var targets = _promotionService.GetTargets(promotionId.Value).ToList();
                if (targets.Any())
                {
                    selectedTargetType = targets[0].TargetType ?? "All";
                    selectedTargetIds = targets.Where(t => t.TargetId.HasValue).Select(t => t.TargetId.Value).ToList();
                }
            }

            ViewBag.SelectedTargetType = selectedTargetType;
            ViewBag.SelectedTargetIds = selectedTargetIds;
        }

        // GET: Admin/Promotion
        public ActionResult Index(int page = 1)
        {
            int pageSize = 20;
            var promotions = _promotionService.GetAll().ToList();

            int totalCount = promotions.Count;
            var pagedPromotions = promotions.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Promotions = pagedPromotions;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return View("~/Views/Admin/Promotion/Index.cshtml");
        }

        // GET: Admin/Promotion/Create
        public ActionResult Create()
        {
            PopulateTargetOptions();
            return View("~/Views/Admin/Promotion/Create.cshtml");
        }

        // POST: Admin/Promotion/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Promotion promotion, string targetType = "All", int[] targetIds = null, int? buyQuantity = null, int? getQuantity = null)
        {
            try
            {
                if (promotion != null && promotion.PromotionType == "BuyXGetY")
                {
                    ModelState.Remove("DiscountPercentage");
                    ModelState.Remove("DiscountAmount");
                    promotion.DiscountPercentage = buyQuantity;
                    promotion.DiscountAmount = getQuantity;
                }

                if (ModelState.IsValid)
                {
                    if (!string.Equals(targetType, "All", StringComparison.OrdinalIgnoreCase) &&
                        (targetIds == null || !targetIds.Any(id => id > 0)))
                    {
                        throw new ArgumentException("Vui lòng chọn ít nhất một danh mục, thương hiệu hoặc sản phẩm áp dụng.");
                    }

                    _promotionService.Create(promotion);
                    _promotionService.ReplaceTargets(promotion.Id, targetType, targetIds);
                    _auditLogService.Log("Promotion", promotion.Id, "Create", Session["UserId"] as int?, null, null, promotion.Name, Request?.UserHostAddress, $"Tạo khuyến mãi {promotion.Name} ({targetType})");
                    TempData["SuccessMessage"] = "Khuyến mãi đã được tạo thành công.";
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi tạo khuyến mãi: " + ex.Message;
            }

            PopulateTargetOptions();
            ViewBag.BuyQuantity = buyQuantity;
            ViewBag.GetQuantity = getQuantity;
            ViewBag.SelectedTargetType = targetType ?? "All";
            ViewBag.SelectedTargetIds = targetIds?.ToList() ?? new List<int>();
            return View("~/Views/Admin/Promotion/Create.cshtml", promotion);
        }

        // GET: Admin/Promotion/Edit/5
        public ActionResult Edit(int id)
        {
            var promotion = _promotionService.GetById(id);
            if (promotion == null)
            {
                return HttpNotFound();
            }

            PopulateTargetOptions(id);
            return View("~/Views/Admin/Promotion/Edit.cshtml", promotion);
        }

        // POST: Admin/Promotion/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Promotion promotion, string targetType = "All", int[] targetIds = null, int? buyQuantity = null, int? getQuantity = null)
        {
            try
            {
                if (promotion != null && promotion.PromotionType == "BuyXGetY")
                {
                    ModelState.Remove("DiscountPercentage");
                    ModelState.Remove("DiscountAmount");
                    promotion.DiscountPercentage = buyQuantity;
                    promotion.DiscountAmount = getQuantity;
                }

                if (ModelState.IsValid)
                {
                    if (!string.Equals(targetType, "All", StringComparison.OrdinalIgnoreCase) &&
                        (targetIds == null || !targetIds.Any(id => id > 0)))
                    {
                        throw new ArgumentException("Vui lòng chọn ít nhất một danh mục, thương hiệu hoặc sản phẩm áp dụng.");
                    }

                    _promotionService.Update(promotion);
                    _promotionService.ReplaceTargets(promotion.Id, targetType, targetIds);
                    _auditLogService.Log("Promotion", promotion.Id, "Update", Session["UserId"] as int?, null, null, promotion.Name, Request?.UserHostAddress, $"Cập nhật khuyến mãi #{promotion.Id} ({targetType})");
                    TempData["SuccessMessage"] = "Khuyến mãi đã được cập nhật thành công.";
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi cập nhật khuyến mãi: " + ex.Message;
            }

            PopulateTargetOptions(promotion?.Id);
            ViewBag.BuyQuantity = buyQuantity;
            ViewBag.GetQuantity = getQuantity;
            ViewBag.SelectedTargetType = targetType ?? "All";
            ViewBag.SelectedTargetIds = targetIds?.ToList() ?? new List<int>();
            return View("~/Views/Admin/Promotion/Edit.cshtml", promotion);
        }

        // GET: Admin/Promotion/Details/5
        public ActionResult Details(int id)
        {
            var promotion = _promotionService.GetById(id);
            if (promotion == null)
            {
                return HttpNotFound();
            }

            var targets = _promotionService.GetTargets(id).ToList();
            var targetDescriptions = new List<string>();
            if (!targets.Any() || targets.Any(t => t.TargetType == "All"))
            {
                targetDescriptions.Add("Toàn bộ cửa hàng");
            }
            else
            {
                var catMap = _categoryService.GetAll().ToDictionary(c => c.Id, c => c.CategoryName);
                var brandMap = _brandService.GetAll().ToDictionary(b => b.Id, b => b.BrandName);
                var prodMap = _productService.GetAll().ToDictionary(p => p.Id, p => p.ProductName);

                foreach (var t in targets)
                {
                    if (!t.TargetId.HasValue) continue;
                    if (t.TargetType == "Category" && catMap.ContainsKey(t.TargetId.Value))
                        targetDescriptions.Add("Danh mục: " + catMap[t.TargetId.Value]);
                    else if (t.TargetType == "Brand" && brandMap.ContainsKey(t.TargetId.Value))
                        targetDescriptions.Add("Thương hiệu: " + brandMap[t.TargetId.Value]);
                    else if (t.TargetType == "Product" && prodMap.ContainsKey(t.TargetId.Value))
                        targetDescriptions.Add("Sản phẩm: " + prodMap[t.TargetId.Value]);
                }
            }

            ViewBag.Promotion = promotion;
            ViewBag.IsValid = _promotionService.IsPromotionValid(id);
            ViewBag.TargetDescriptions = targetDescriptions;

            return View("~/Views/Admin/Promotion/Details.cshtml");
        }

        // POST: Admin/Promotion/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            try
            {
                _promotionService.Delete(id);
                _auditLogService.Log("Promotion", id, "Delete", Session["UserId"] as int?, null, null, null, Request?.UserHostAddress, $"Xóa khuyến mãi #{id}");
                TempData["SuccessMessage"] = "Khuyến mãi đã được xóa thành công.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi khi xóa khuyến mãi: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}


