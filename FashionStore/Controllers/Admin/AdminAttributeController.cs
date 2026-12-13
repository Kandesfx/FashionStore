using System;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminAttributeController : Controller
    {
        private readonly IMaterialService _materialService;
        private readonly IAttributeService _attributeService;

        public AdminAttributeController(IMaterialService materialService, IAttributeService attributeService)
        {
            _materialService = materialService;
            _attributeService = attributeService;
        }

        // GET: Admin/Attribute
        public ActionResult Index(string tab = "material")
        {
            ViewBag.Materials = _materialService.GetAll();
            ViewBag.Sizes = _attributeService.GetAllSizes();
            ViewBag.Colors = _attributeService.GetAllColors();
            ViewBag.ActiveTab = tab;
            return View("~/Views/Admin/Attribute/Index.cshtml");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddMaterial(string materialName, string description)
        {
            try
            {
                _materialService.Add(new Material
                {
                    MaterialName = materialName,
                    Description = description,
                    IsActive = true
                });
                TempData["SuccessMessage"] = "Đã thêm chất liệu mới.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { tab = "material" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteMaterial(int id)
        {
            try
            {
                _materialService.Delete(id);
                TempData["SuccessMessage"] = "Đã ẩn chất liệu.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { tab = "material" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleMaterial(int id)
        {
            try
            {
                var material = _materialService.GetById(id);
                if (material == null)
                    throw new InvalidOperationException("Chất liệu không tồn tại.");

                if (material.IsActive)
                {
                    _materialService.Delete(id);
                    TempData["SuccessMessage"] = "Đã ẩn chất liệu.";
                }
                else
                {
                    material.IsActive = true;
                    _materialService.Update(material);
                    TempData["SuccessMessage"] = "Đã kích hoạt lại chất liệu.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { tab = "material" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddSize(string sizeCode, string sizeName, string sizeGroup, int? displayOrder = 0)
        {
            try
            {
                _attributeService.AddSize(new Size
                {
                    SizeCode = sizeCode,
                    SizeName = string.IsNullOrWhiteSpace(sizeName) ? $"Size {sizeCode}" : sizeName,
                    SizeGroup = sizeGroup,
                    DisplayOrder = displayOrder ?? 0,
                    IsActive = true
                });
                TempData["SuccessMessage"] = "Đã thêm kích cỡ mới.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { tab = "size" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleSize(int id)
        {
            try
            {
                _attributeService.ToggleSizeStatus(id);
                TempData["SuccessMessage"] = "Đã cập nhật trạng thái kích cỡ.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { tab = "size" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddColor(string colorName, string hexCode, int? displayOrder = 0)
        {
            try
            {
                _attributeService.AddColor(new Color
                {
                    ColorName = colorName,
                    HexCode = hexCode,
                    DisplayOrder = displayOrder ?? 0,
                    IsActive = true
                });
                TempData["SuccessMessage"] = "Đã thêm màu sắc mới.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { tab = "color" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleColor(int id)
        {
            try
            {
                _attributeService.ToggleColorStatus(id);
                TempData["SuccessMessage"] = "Đã cập nhật trạng thái màu sắc.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { tab = "color" });
        }
    }
}
