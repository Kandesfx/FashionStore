using System;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    [AuthorizeRole("User", "Admin")]
    public class AddressController : Controller
    {
        private readonly IAddressService _addressService;

        public AddressController(IAddressService addressService)
        {
            _addressService = addressService;
        }

        private int CurrentUserId => (int)Session["UserId"];

        // GET: Address
        public ActionResult Index()
        {
            var addresses = _addressService.GetByUserId(CurrentUserId);
            return View(addresses);
        }

        // GET: Address/Create
        public ActionResult Create()
        {
            return View(new Address { AddressType = "Home" });
        }

        // POST: Address/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Address model)
        {
            model.UserId = CurrentUserId;
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                _addressService.Create(model);
                TempData["SuccessMessage"] = "Đã thêm địa chỉ giao hàng mới.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // GET: Address/Edit/5
        public ActionResult Edit(int id)
        {
            var address = _addressService.GetById(id, CurrentUserId);
            if (address == null)
                return HttpNotFound();

            return View(address);
        }

        // POST: Address/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Address model)
        {
            model.UserId = CurrentUserId;
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                _addressService.Update(model, CurrentUserId);
                TempData["SuccessMessage"] = "Đã cập nhật địa chỉ giao hàng.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(model);
            }
        }

        // POST: Address/SetDefault/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SetDefault(int id)
        {
            try
            {
                _addressService.SetDefault(id, CurrentUserId);
                TempData["SuccessMessage"] = "Đã đặt làm địa chỉ mặc định.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index");
        }

        // POST: Address/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            try
            {
                _addressService.Delete(id, CurrentUserId);
                TempData["SuccessMessage"] = "Đã xóa địa chỉ giao hàng.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index");
        }
    }
}
