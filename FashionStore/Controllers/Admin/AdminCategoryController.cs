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
    public class AdminCategoryController : Controller
    {
        private readonly ICategoryService _categoryService;

        public AdminCategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // GET: Admin/Category
        public ActionResult Index()
        {
            var categories = _categoryService.GetAll()
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.CategoryName)
                .ToList();

            var counts = new Dictionary<int, int>();
            foreach (var c in categories)
            {
                counts[c.Id] = _categoryService.GetProductCount(c.Id);
            }

            ViewBag.ProductCounts = counts;
            ViewBag.ParentMap = categories.ToDictionary(c => c.Id, c => c.CategoryName);
            return View("~/Views/Admin/Category/Index.cshtml", categories);
        }

        // GET: Admin/Category/Create
        public ActionResult Create()
        {
            ViewBag.ParentCategories = _categoryService.GetRootCategories();
            return View("~/Views/Admin/Category/Create.cshtml", new Category { IsActive = true });
        }

        // POST: Admin/Category/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Category model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ParentCategories = _categoryService.GetRootCategories();
                return View("~/Views/Admin/Category/Create.cshtml", model);
            }

            try
            {
                _categoryService.Add(model);
                TempData["SuccessMessage"] = "Thêm danh mục thành công.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.ParentCategories = _categoryService.GetRootCategories();
                return View("~/Views/Admin/Category/Create.cshtml", model);
            }
        }

        // GET: Admin/Category/Edit/5
        public ActionResult Edit(int id)
        {
            var category = _categoryService.GetById(id);
            if (category == null)
                return HttpNotFound();

            ViewBag.ParentCategories = _categoryService.GetRootCategories().Where(c => c.Id != id).ToList();
            return View("~/Views/Admin/Category/Edit.cshtml", category);
        }

        // POST: Admin/Category/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Category model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.ParentCategories = _categoryService.GetRootCategories().Where(c => c.Id != model.Id).ToList();
                return View("~/Views/Admin/Category/Edit.cshtml", model);
            }

            try
            {
                _categoryService.Update(model);
                TempData["SuccessMessage"] = "Cập nhật danh mục thành công.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.ParentCategories = _categoryService.GetRootCategories().Where(c => c.Id != model.Id).ToList();
                return View("~/Views/Admin/Category/Edit.cshtml", model);
            }
        }

        // POST: Admin/Category/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            try
            {
                _categoryService.Delete(id);
                TempData["SuccessMessage"] = "Đã vô hiệu hóa danh mục.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
