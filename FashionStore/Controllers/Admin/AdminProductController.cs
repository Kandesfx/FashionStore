using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Web;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Models.ViewModels;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IProductVariantService _productVariantService;
        private readonly IBrandService _brandService;
        private readonly IMaterialService _materialService;
        private readonly IAttributeService _attributeService;
        private readonly IProductImageService _productImageService;
        private readonly IAuditLogService _auditLogService;

        public AdminProductController(
            IProductService productService,
            ICategoryService categoryService,
            IProductVariantService productVariantService,
            IBrandService brandService,
            IMaterialService materialService,
            IAttributeService attributeService,
            IProductImageService productImageService,
            IAuditLogService auditLogService)
        {
            _productService = productService;
            _categoryService = categoryService;
            _productVariantService = productVariantService;
            _brandService = brandService;
            _materialService = materialService;
            _attributeService = attributeService;
            _productImageService = productImageService;
            _auditLogService = auditLogService;
        }

        // GET: Admin/Product
        public ActionResult Index(int page = 1)
        {
            int pageSize = 10;
            int totalCount;
            var products = _productService.GetAllProductsWithPaging(page, pageSize, out totalCount);
            
            ViewBag.Products = products;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)System.Math.Ceiling(totalCount / (double)pageSize);
            
            return View("~/Views/Admin/Product/Index.cshtml");
        }

        // GET: Admin/Product/Details/5
        public ActionResult Details(int id)
        {
            var product = _productService.GetById(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return View("~/Views/Admin/Product/Details.cshtml", product);
        }

        private List<string> GetImageOptions()
        {
            try
            {
                var images = new List<string>();
                var imageFolder = Server.MapPath("~/Image");
                if (Directory.Exists(imageFolder))
                {
                    var supportedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                    images = Directory
                        .GetFiles(imageFolder)
                        .Where(f =>
                        {
                            var extension = Path.GetExtension(f).ToLower();
                            var fileNameWithoutExt = Path.GetFileNameWithoutExtension(f);
                            // Chỉ lấy ảnh chính, bỏ qua các file _detail
                            return supportedExtensions.Contains(extension)
                                && fileNameWithoutExt.IndexOf("_detail", StringComparison.OrdinalIgnoreCase) < 0;
                        })
                        .Select(f => "/Image/" + Path.GetFileName(f))
                        .OrderBy(f => f)
                        .ToList();

                    var uploadFolder = Path.Combine(imageFolder, "Uploads");
                    if (Directory.Exists(uploadFolder))
                    {
                        var uploaded = Directory
                            .GetFiles(uploadFolder)
                            .Where(f => supportedExtensions.Contains(Path.GetExtension(f).ToLower()))
                            .Select(f => "/Image/Uploads/" + Path.GetFileName(f))
                            .OrderByDescending(f => f);
                        images.InsertRange(0, uploaded);
                    }
                }
                return images;
            }
            catch
            {
                return new List<string>();
            }
        }

        private List<string> GetDetailImageOptions(string suffix)
        {
            try
            {
                var supportedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var detailImages = new List<string>();
                var imageFolder = Server.MapPath("~/Image");
                if (Directory.Exists(imageFolder))
                {
                    detailImages = Directory
                        .GetFiles(imageFolder)
                        .Where(f => Path.GetFileName(f).EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                        .Select(f => "/Image/" + Path.GetFileName(f))
                        .OrderBy(f => f)
                        .ToList();

                    var uploadFolder = Path.Combine(imageFolder, "Uploads");
                    if (Directory.Exists(uploadFolder))
                    {
                        var prefix = Path.GetFileNameWithoutExtension(suffix);
                        var uploaded = Directory
                            .GetFiles(uploadFolder)
                            .Where(f => supportedExtensions.Contains(Path.GetExtension(f).ToLower())
                                     && Path.GetFileNameWithoutExtension(f).IndexOf(prefix, StringComparison.OrdinalIgnoreCase) >= 0)
                            .Select(f => "/Image/Uploads/" + Path.GetFileName(f))
                            .OrderByDescending(f => f);
                        detailImages.InsertRange(0, uploaded);
                    }
                }
                return detailImages;
            }
            catch
            {
                return new List<string>();
            }
        }

        private void PopulateDropdowns()
        {
            ViewBag.Categories = _categoryService.GetActiveCategories();
            ViewBag.Brands = _brandService.GetActiveBrands();
            ViewBag.Materials = _materialService.GetActiveMaterials();
            ViewBag.Sizes = _attributeService.GetActiveSizes();
            ViewBag.Colors = _attributeService.GetActiveColors();
            ViewBag.GenderOptions = new[] { "Nam", "Nữ", "Unisex", "Trẻ em" };
            ViewBag.SeasonOptions = new[] { "Xuân-Hè", "Thu-Đông", "Quanh năm" };
            ViewBag.ImageOptions = GetImageOptions();
            ViewBag.Detail1Options = GetDetailImageOptions("detail1.jpg");
            ViewBag.Detail2Options = GetDetailImageOptions("detail2.jpg");
        }

        private List<ProductVariant> BuildVariantsFromInput(List<ProductVariantInput> inputs)
        {
            if (inputs == null || !inputs.Any())
                return new List<ProductVariant>();

            var sizeMap = _attributeService.GetAllSizes().ToDictionary(s => s.Id, s => s.SizeCode);
            var colorMap = _attributeService.GetAllColors().ToDictionary(c => c.Id, c => c.ColorName);

            return inputs
                .Where(v => v.SizeId.HasValue || v.ColorId.HasValue || !string.IsNullOrWhiteSpace(v.SKU) || !string.IsNullOrWhiteSpace(v.Size) || !string.IsNullOrWhiteSpace(v.Color))
                .Select(v => new ProductVariant
                {
                    SKU = v.SKU,
                    SizeId = v.SizeId,
                    ColorId = v.ColorId,
                    Size = v.SizeId.HasValue && sizeMap.ContainsKey(v.SizeId.Value) ? sizeMap[v.SizeId.Value] : v.Size,
                    Color = v.ColorId.HasValue && colorMap.ContainsKey(v.ColorId.Value) ? colorMap[v.ColorId.Value] : v.Color,
                    Price = v.Price,
                    Stock = v.Stock,
                    IsActive = true,
                    CreatedDate = DateTime.Now
                }).ToList();
        }

        private List<ProductImage> BuildGalleryImagesFromInput(ProductViewModel model)
        {
            var result = new List<ProductImage>();
            if (model.GalleryImages != null)
            {
                int order = 1;
                foreach (var img in model.GalleryImages.Where(g => g != null && !string.IsNullOrWhiteSpace(g.ImageUrl)))
                {
                    result.Add(new ProductImage
                    {
                        ImageUrl = img.ImageUrl.Trim(),
                        ColorId = img.ColorId,
                        AltText = string.IsNullOrWhiteSpace(img.AltText) ? model.ProductName : img.AltText.Trim(),
                        IsPrimary = img.IsPrimary,
                        DisplayOrder = img.DisplayOrder > 0 ? img.DisplayOrder : order
                    });
                    order++;
                }
            }

            if (!result.Any())
            {
                if (!string.IsNullOrWhiteSpace(model.ImageUrl))
                    result.Add(new ProductImage { ImageUrl = model.ImageUrl.Trim(), AltText = model.ProductName, IsPrimary = true, DisplayOrder = 1 });
                if (!string.IsNullOrWhiteSpace(model.Detail1))
                    result.Add(new ProductImage { ImageUrl = model.Detail1.Trim(), AltText = model.ProductName, IsPrimary = false, DisplayOrder = 2 });
                if (!string.IsNullOrWhiteSpace(model.Detail2))
                    result.Add(new ProductImage { ImageUrl = model.Detail2.Trim(), AltText = model.ProductName, IsPrimary = false, DisplayOrder = 3 });
            }

            return result;
        }

        // GET: Admin/Product/Create
        public ActionResult Create()
        {
            PopulateDropdowns();
            return View("~/Views/Admin/Product/Create.cshtml", new ProductViewModel { IsActive = true });
        }

        private string SaveUploadedImage(HttpPostedFileBase file, string prefix)
        {
            if (file == null || file.ContentLength == 0)
                return null;

            var ext = Path.GetExtension(file.FileName)?.ToLowerInvariant();
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
            if (string.IsNullOrEmpty(ext) || !allowedExtensions.Contains(ext))
            {
                throw new InvalidOperationException("Định dạng ảnh không hợp lệ. Chỉ chấp nhận .jpg, .jpeg, .png, .gif, .webp.");
            }

            const int maxBytes = 5 * 1024 * 1024;
            if (file.ContentLength > maxBytes)
            {
                throw new InvalidOperationException("Dung lượng file ảnh vượt quá giới hạn 5MB.");
            }

            var uploadFolder = Server.MapPath("~/Image/Uploads");
            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            var fileName = $"{prefix}_{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid().ToString("N").Substring(0, 6)}{ext}";
            var fullPath = Path.Combine(uploadFolder, fileName);
            file.SaveAs(fullPath);

            return "/Image/Uploads/" + fileName;
        }

        // POST: Admin/Product/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            ProductViewModel model,
            HttpPostedFileBase imageFile = null,
            HttpPostedFileBase detail1File = null,
            HttpPostedFileBase detail2File = null)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View("~/Views/Admin/Product/Create.cshtml", model);
            }

            try
            {
                var uploadedMain = SaveUploadedImage(imageFile, "product");
                if (!string.IsNullOrEmpty(uploadedMain))
                    model.ImageUrl = uploadedMain;

                var uploadedDetail1 = SaveUploadedImage(detail1File, "detail1");
                if (!string.IsNullOrEmpty(uploadedDetail1))
                    model.Detail1 = uploadedDetail1;

                var uploadedDetail2 = SaveUploadedImage(detail2File, "detail2");
                if (!string.IsNullOrEmpty(uploadedDetail2))
                    model.Detail2 = uploadedDetail2;

                var product = new Product
                {
                    ProductName = model.ProductName,
                    Description = model.Description,
                    Price = model.Price,
                    DiscountPrice = model.DiscountPrice,
                    CostPrice = model.CostPrice,
                    CategoryId = model.CategoryId,
                    BrandId = model.BrandId,
                    MaterialId = model.MaterialId,
                    TargetGender = model.TargetGender,
                    Season = model.Season,
                    SKU = model.SKU,
                    ImageUrl = model.ImageUrl,
                    Detail1 = model.Detail1,
                    Detail2 = model.Detail2,
                    Stock = model.Stock,
                    Featured = model.Featured,
                    IsActive = model.IsActive,
                    CreatedDate = System.DateTime.Now
                };

                var variants = BuildVariantsFromInput(model.Variants);
                if (variants.Any())
                {
                    product.Stock = variants.Sum(v => v.Stock);
                }

                _productService.Add(product);

                // Save variants
                if (variants.Any())
                {
                    _productVariantService.ReplaceVariants(product.Id, variants);
                }

                // Save gallery images (ProductImage)
                var galleryImages = BuildGalleryImagesFromInput(model);
                _productImageService.ReplaceImages(product.Id, galleryImages);

                _auditLogService.Log("Product", product.Id, "Create", Session["UserId"] as int?, null, null, product.ProductName, Request?.UserHostAddress, $"Tạo sản phẩm {product.ProductName}");
                return RedirectToAction("Index");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                PopulateDropdowns();
                return View("~/Views/Admin/Product/Create.cshtml", model);
            }
        }

        // GET: Admin/Product/Edit/5
        public ActionResult Edit(int id)
        {
            var product = _productService.GetById(id);
            if (product == null)
            {
                return HttpNotFound();
            }

            var variants = _productVariantService.GetByProductId(product.Id)
                .Where(v => v.IsActive)
                .Select(v => new ProductVariantInput
                {
                    SKU = v.SKU,
                    SizeId = v.SizeId,
                    ColorId = v.ColorId,
                    Size = v.Size,
                    Color = v.Color,
                    Price = v.Price,
                    Stock = v.Stock
                }).ToList();

            var galleryImages = _productImageService.GetByProductId(product.Id)
                .Select(img => new ProductImageInput
                {
                    ImageUrl = img.ImageUrl,
                    ColorId = img.ColorId,
                    AltText = img.AltText,
                    IsPrimary = img.IsPrimary,
                    DisplayOrder = img.DisplayOrder
                }).ToList();

            var model = new ProductViewModel
            {
                Id = product.Id,
                ProductName = product.ProductName,
                Description = product.Description,
                Price = product.Price,
                DiscountPrice = product.DiscountPrice,
                CostPrice = product.CostPrice,
                CategoryId = product.CategoryId,
                BrandId = product.BrandId,
                MaterialId = product.MaterialId,
                TargetGender = product.TargetGender,
                Season = product.Season,
                SKU = product.SKU,
                ImageUrl = product.ImageUrl,
                Detail1 = product.Detail1,
                Detail2 = product.Detail2,
                Stock = product.Stock,
                Featured = product.Featured,
                IsActive = product.IsActive,
                Variants = variants,
                GalleryImages = galleryImages
            };

            PopulateDropdowns();
            return View("~/Views/Admin/Product/Edit.cshtml", model);
        }

        // POST: Admin/Product/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(
            ProductViewModel model,
            HttpPostedFileBase imageFile = null,
            HttpPostedFileBase detail1File = null,
            HttpPostedFileBase detail2File = null,
            bool variantsSubmitted = false)
        {
            if (!ModelState.IsValid)
            {
                PopulateDropdowns();
                return View("~/Views/Admin/Product/Edit.cshtml", model);
            }

            try
            {
                var product = _productService.GetById(model.Id);
                if (product == null)
                {
                    return HttpNotFound();
                }

                var uploadedMain = SaveUploadedImage(imageFile, "product");
                if (!string.IsNullOrEmpty(uploadedMain))
                    model.ImageUrl = uploadedMain;

                var uploadedDetail1 = SaveUploadedImage(detail1File, "detail1");
                if (!string.IsNullOrEmpty(uploadedDetail1))
                    model.Detail1 = uploadedDetail1;

                var uploadedDetail2 = SaveUploadedImage(detail2File, "detail2");
                if (!string.IsNullOrEmpty(uploadedDetail2))
                    model.Detail2 = uploadedDetail2;

                var variants = (variantsSubmitted || model.Variants != null)
                    ? BuildVariantsFromInput(model.Variants)
                    : null;

                product.ProductName = model.ProductName;
                product.Description = model.Description;
                product.Price = model.Price;
                product.DiscountPrice = model.DiscountPrice;
                product.CostPrice = model.CostPrice;
                product.CategoryId = model.CategoryId;
                product.BrandId = model.BrandId;
                product.MaterialId = model.MaterialId;
                product.TargetGender = model.TargetGender;
                product.Season = model.Season;
                product.SKU = model.SKU;
                product.ImageUrl = model.ImageUrl;
                product.Detail1 = model.Detail1;
                product.Detail2 = model.Detail2;
                product.Stock = (variants != null && variants.Any()) ? variants.Sum(v => v.Stock) : model.Stock;
                product.Featured = model.Featured;
                product.IsActive = model.IsActive;

                _productService.Update(product);

                // Save variants (cho phép xóa hết biến thể nếu form gửi variantsSubmitted=true)
                if (variants != null)
                {
                    _productVariantService.ReplaceVariants(product.Id, variants);
                }

                // Save gallery images (ProductImage)
                var galleryImages = BuildGalleryImagesFromInput(model);
                _productImageService.ReplaceImages(product.Id, galleryImages);

                _auditLogService.Log("Product", product.Id, "Update", Session["UserId"] as int?, null, null, product.ProductName, Request?.UserHostAddress, $"Cập nhật sản phẩm #{product.Id}");
                return RedirectToAction("Index");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                PopulateDropdowns();
                return View("~/Views/Admin/Product/Edit.cshtml", model);
            }
        }

        // GET: Admin/Product/Delete/5
        public ActionResult Delete(int id)
        {
            var product = _productService.GetById(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return View("~/Views/Admin/Product/Delete.cshtml", product);
        }

        // POST: Admin/Product/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            try
            {
                var product = _productService.GetById(id);
                _productService.Delete(id);
                _auditLogService.Log("Product", id, "Delete", Session["UserId"] as int?, null, product?.ProductName, null, Request?.UserHostAddress, $"Xóa sản phẩm #{id}");
                return RedirectToAction("Index");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                var product = _productService.GetById(id);
                return View("~/Views/Admin/Product/Delete.cshtml", product);
            }
        }
    }
}

