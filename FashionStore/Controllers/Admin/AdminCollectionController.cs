using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminCollectionController : Controller
    {
        private readonly ICollectionService _collectionService;
        private readonly IProductService _productService;
        private readonly IAuditLogService _auditLogService;

        public AdminCollectionController(
            ICollectionService collectionService,
            IProductService productService,
            IAuditLogService auditLogService)
        {
            _collectionService = collectionService;
            _productService = productService;
            _auditLogService = auditLogService;
        }

        private List<string> GetImageOptions()
        {
            try
            {
                var imageFolder = Server.MapPath("~/Image");
                if (!Directory.Exists(imageFolder))
                    return new List<string>();

                var supported = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                return Directory.GetFiles(imageFolder)
                    .Where(f => supported.Contains(Path.GetExtension(f).ToLower()) &&
                                Path.GetFileNameWithoutExtension(f).IndexOf("_detail", StringComparison.OrdinalIgnoreCase) < 0)
                    .Select(f => "/Image/" + Path.GetFileName(f))
                    .OrderBy(x => x)
                    .ToList();
            }
            catch
            {
                return new List<string>();
            }
        }

        private void PopulateViewData(int? collectionId = null)
        {
            ViewBag.Products = _productService.GetActiveProducts().OrderBy(p => p.ProductName).ToList();
            ViewBag.ImageOptions = GetImageOptions();
            ViewBag.SelectedProductIds = collectionId.HasValue
                ? _collectionService.GetCollectionProductIds(collectionId.Value).ToList()
                : new List<int>();
        }

        // GET: AdminCollection
        public ActionResult Index()
        {
            var collections = _collectionService.GetAll().ToList();
            return View("~/Views/Admin/Collection/Index.cshtml", collections);
        }

        // GET: AdminCollection/Create
        public ActionResult Create()
        {
            PopulateViewData();
            return View("~/Views/Admin/Collection/Create.cshtml", new Collection { IsActive = true });
        }

        // POST: AdminCollection/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Collection model, int[] productIds = null)
        {
            if (!ModelState.IsValid)
            {
                PopulateViewData();
                ViewBag.SelectedProductIds = productIds?.ToList() ?? new List<int>();
                return View("~/Views/Admin/Collection/Create.cshtml", model);
            }

            try
            {
                _collectionService.Create(model, productIds);
                _auditLogService.Log("Collection", model.Id, "Create", Session["UserId"] as int?, null, null, model.Name, Request?.UserHostAddress, $"Tạo bộ sưu tập {model.Name}");
                TempData["SuccessMessage"] = "Đã tạo bộ sưu tập mới.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                PopulateViewData();
                ViewBag.SelectedProductIds = productIds?.ToList() ?? new List<int>();
                return View("~/Views/Admin/Collection/Create.cshtml", model);
            }
        }

        // GET: AdminCollection/Edit/5
        public ActionResult Edit(int id)
        {
            var collection = _collectionService.GetById(id);
            if (collection == null)
                return HttpNotFound();

            PopulateViewData(id);
            return View("~/Views/Admin/Collection/Edit.cshtml", collection);
        }

        // POST: AdminCollection/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Collection model, int[] productIds = null)
        {
            if (!ModelState.IsValid)
            {
                PopulateViewData(model?.Id);
                ViewBag.SelectedProductIds = productIds?.ToList() ?? new List<int>();
                return View("~/Views/Admin/Collection/Edit.cshtml", model);
            }

            try
            {
                _collectionService.Update(model, productIds);
                _auditLogService.Log("Collection", model.Id, "Update", Session["UserId"] as int?, null, null, model.Name, Request?.UserHostAddress, $"Cập nhật bộ sưu tập #{model.Id}");
                TempData["SuccessMessage"] = "Đã cập nhật bộ sưu tập.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                PopulateViewData(model?.Id);
                ViewBag.SelectedProductIds = productIds?.ToList() ?? new List<int>();
                return View("~/Views/Admin/Collection/Edit.cshtml", model);
            }
        }

        // POST: AdminCollection/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            try
            {
                var existing = _collectionService.GetById(id);
                _collectionService.Delete(id);
                _auditLogService.Log("Collection", id, "Delete", Session["UserId"] as int?, null, existing?.Name, null, Request?.UserHostAddress, $"Xóa bộ sưu tập #{id}");
                TempData["SuccessMessage"] = "Đã xóa bộ sưu tập.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
