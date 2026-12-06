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
    public class AdminBrandController : Controller
    {
        private readonly IBrandService _brandService;

        public AdminBrandController(IBrandService brandService)
        {
            _brandService = brandService;
        }

        // GET: Admin/Brand
        public ActionResult Index()
        {
            var brands = _brandService.GetAll().ToList();
            var counts = new Dictionary<int, int>();
            foreach (var b in brands)
            {
                counts[b.Id] = _brandService.GetProductCount(b.Id);
            }
            ViewBag.ProductCounts = counts;
            return View("~/Views/Admin/Brand/Index.cshtml", brands);
        }

        // GET: Admin/Brand/Create
        public ActionResult Create()
        {
            return View("~/Views/Admin/Brand/Create.cshtml", new Brand { IsActive = true });
        }

        // POST: Admin/Brand/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Brand model)
        {
            if (!ModelState.IsValid)
                return View("~/Views/Admin/Brand/Create.cshtml", model);

            try
            {
                _brandService.Add(model);
                TempData["SuccessMessage"] = "Thêm thương hiệu thành công.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("~/Views/Admin/Brand/Create.cshtml", model);
            }
        }

        // GET: Admin/Brand/Edit/5
        public ActionResult Edit(int id)
        {
            var brand = _brandService.GetById(id);
            if (brand == null)
                return HttpNotFound();

            return View("~/Views/Admin/Brand/Edit.cshtml", brand);
        }

        // POST: Admin/Brand/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Brand model)
        {
            if (!ModelState.IsValid)
                return View("~/Views/Admin/Brand/Edit.cshtml", model);

            try
            {
                _brandService.Update(model);
                TempData["SuccessMessage"] = "Cập nhật thương hiệu thành công.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("~/Views/Admin/Brand/Edit.cshtml", model);
            }
        }

        // POST: Admin/Brand/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            try
            {
                _brandService.Delete(id);
                TempData["SuccessMessage"] = "Đã vô hiệu hóa thương hiệu.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
