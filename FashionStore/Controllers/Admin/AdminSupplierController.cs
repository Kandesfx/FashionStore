using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminSupplierController : Controller
    {
        private readonly ISupplierService _supplierService;

        public AdminSupplierController(ISupplierService supplierService)
        {
            _supplierService = supplierService;
        }

        // GET: Admin/Supplier
        public ActionResult Index()
        {
            var suppliers = _supplierService.GetAll().ToList();
            return View("~/Views/Admin/Supplier/Index.cshtml", suppliers);
        }

        // GET: Admin/Supplier/Create
        public ActionResult Create()
        {
            return View("~/Views/Admin/Supplier/Create.cshtml", new Supplier { IsActive = true });
        }

        // POST: Admin/Supplier/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Supplier model)
        {
            if (!ModelState.IsValid)
                return View("~/Views/Admin/Supplier/Create.cshtml", model);

            try
            {
                _supplierService.Add(model);
                TempData["SuccessMessage"] = "Thêm nhà cung cấp thành công.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("~/Views/Admin/Supplier/Create.cshtml", model);
            }
        }

        // GET: Admin/Supplier/Edit/5
        public ActionResult Edit(int id)
        {
            var supplier = _supplierService.GetById(id);
            if (supplier == null)
                return HttpNotFound();

            return View("~/Views/Admin/Supplier/Edit.cshtml", supplier);
        }

        // POST: Admin/Supplier/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Supplier model)
        {
            if (!ModelState.IsValid)
                return View("~/Views/Admin/Supplier/Edit.cshtml", model);

            try
            {
                _supplierService.Update(model);
                TempData["SuccessMessage"] = "Cập nhật nhà cung cấp thành công.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("~/Views/Admin/Supplier/Edit.cshtml", model);
            }
        }

        // POST: Admin/Supplier/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            try
            {
                _supplierService.Delete(id);
                TempData["SuccessMessage"] = "Đã vô hiệu hóa nhà cung cấp.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
