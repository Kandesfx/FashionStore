using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    public class ProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IProductVariantService _productVariantService;
        private readonly IBrandService _brandService;
        private readonly IMaterialService _materialService;
        private readonly IAttributeService _attributeService;
        private readonly IWishlistService _wishlistService;
        private readonly IProductImageService _productImageService;
        private readonly IPromotionService _promotionService;

        public ProductController(
            IProductService productService,
            ICategoryService categoryService,
            IProductVariantService productVariantService,
            IBrandService brandService,
            IMaterialService materialService,
            IAttributeService attributeService,
            IWishlistService wishlistService,
            IProductImageService productImageService,
            IPromotionService promotionService)
        {
            _productService = productService;
            _categoryService = categoryService;
            _productVariantService = productVariantService;
            _brandService = brandService;
            _materialService = materialService;
            _attributeService = attributeService;
            _wishlistService = wishlistService;
            _productImageService = productImageService;
            _promotionService = promotionService;
        }

        // GET: Product
        public ActionResult Index(
            int? categoryId,
            string category,
            int? brandId,
            int? materialId,
            string gender,
            int? sizeId,
            int? colorId,
            decimal? minPrice,
            decimal? maxPrice,
            string q,
            string sortBy,
            int page = 1)
        {
            var activeCategories = _categoryService.GetActiveCategories().ToList();

            // Map category slug/name -> categoryId (hỗ trợ link ở footer/header)
            if (!categoryId.HasValue && !string.IsNullOrWhiteSpace(category))
            {
                var matchedCategory = activeCategories.FirstOrDefault(c =>
                    string.Equals(c.Slug, category, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.CategoryName, category, StringComparison.OrdinalIgnoreCase));

                if (matchedCategory != null)
                {
                    categoryId = matchedCategory.Id;
                    ViewBag.CurrentCategorySlug = matchedCategory.Slug;
                }
            }

            const int pageSize = 12;
            int totalCount;
            var pagedProducts = _productService.FilterCatalog(
                categoryId,
                brandId,
                materialId,
                gender,
                sizeId,
                colorId,
                minPrice,
                maxPrice,
                q,
                sortBy,
                page,
                pageSize,
                out totalCount).ToList();

            var wishlistIds = new HashSet<int>();
            if (Session["UserId"] != null)
            {
                var userId = (int)Session["UserId"];
                wishlistIds = new HashSet<int>(_wishlistService.GetUserWishlist(userId).Select(w => w.ProductId));
            }

            ViewBag.Categories = activeCategories;
            ViewBag.Brands = _brandService.GetActiveBrands().ToList();
            ViewBag.Materials = _materialService.GetActiveMaterials().ToList();
            ViewBag.Sizes = _attributeService.GetActiveSizes().ToList();
            ViewBag.Colors = _attributeService.GetActiveColors().ToList();
            ViewBag.GenderOptions = new[] { "Nam", "Nữ", "Unisex", "Trẻ em" };

            ViewBag.CurrentCategoryId = categoryId;
            ViewBag.CurrentCategorySlug = ViewBag.CurrentCategorySlug ?? category;
            ViewBag.CurrentBrandId = brandId;
            ViewBag.CurrentMaterialId = materialId;
            ViewBag.CurrentGender = gender;
            ViewBag.CurrentSizeId = sizeId;
            ViewBag.CurrentColorId = colorId;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.SearchTerm = q;
            ViewBag.SortBy = sortBy;
            ViewBag.CurrentPage = page;
            ViewBag.TotalCount = totalCount;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            ViewBag.Products = pagedProducts;
            ViewBag.WishlistProductIds = wishlistIds;

            return View();
        }

        // GET: Product/Details/5
        public ActionResult Details(int id)
        {
            var product = _productService.GetById(id);
            if (product == null || !product.IsActive)
            {
                return HttpNotFound();
            }

            // Get product variants (size, color)
            var variants = _productVariantService.GetByProductId(id).Where(v => v.IsActive).ToList();

            var variantsForJson = variants.Select(v => new
            {
                Id = v.Id,
                Size = v.Size,
                Color = v.Color,
                SKU = v.SKU,
                Price = v.Price,
                Stock = v.Stock,
                ImageUrl = v.ImageUrl,
                IsActive = v.IsActive
            }).ToList();

            var sizes = variants.Where(v => !string.IsNullOrEmpty(v.Size))
                               .Select(v => v.Size)
                               .Distinct()
                               .OrderBy(s => s)
                               .ToList();

            var colors = variants.Where(v => !string.IsNullOrEmpty(v.Color))
                                .Select(v => v.Color)
                                .Distinct()
                                .OrderBy(c => c)
                                .ToList();

            var relatedProducts = _productService.GetProductsByCategory(product.CategoryId)
                .Where(p => p.Id != id)
                .Take(4)
                .ToList();

            bool isInWishlist = false;
            if (Session["UserId"] != null)
            {
                isInWishlist = _wishlistService.IsInWishlist((int)Session["UserId"], id);
            }

            var productImages = _productImageService.GetByProductId(id).ToList();
            var activePromotions = _promotionService.GetApplicablePromotions(productId: id).ToList();
            var colorHexMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var c in _attributeService.GetActiveColors())
            {
                if (!string.IsNullOrWhiteSpace(c.ColorName) && !string.IsNullOrWhiteSpace(c.HexCode))
                {
                    var key = c.ColorName.Trim();
                    if (!colorHexMap.ContainsKey(key))
                    {
                        colorHexMap[key] = c.HexCode.Trim();
                    }
                }
            }

            ViewBag.RelatedProducts = relatedProducts;
            ViewBag.Variants = variantsForJson;
            ViewBag.Sizes = sizes;
            ViewBag.Colors = colors;
            ViewBag.ColorHexMap = colorHexMap;
            ViewBag.IsInWishlist = isInWishlist;
            ViewBag.ProductImages = productImages;
            ViewBag.ActivePromotions = activePromotions;
            return View(product);
        }

        // GET: Product/Search
        public ActionResult Search(string q, int page = 1)
        {
            if (string.IsNullOrWhiteSpace(q))
            {
                return RedirectToAction("Index");
            }

            var products = _productService.SearchProducts(q).ToList();

            int pageSize = 12;
            int totalCount = products.Count;
            var pagedProducts = products.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.SearchTerm = q;
            ViewBag.Products = pagedProducts;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return View();
        }
    }
}
