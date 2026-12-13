using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Services.Interfaces;
using Newtonsoft.Json;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminStockReceiptController : Controller
    {
        private readonly IStockReceiptService _stockReceiptService;
        private readonly ISupplierService _supplierService;
        private readonly IProductService _productService;
        private readonly IProductVariantService _productVariantService;
        private readonly IAuditLogService _auditLogService;

        public AdminStockReceiptController(
            IStockReceiptService stockReceiptService,
            ISupplierService supplierService,
            IProductService productService,
            IProductVariantService productVariantService,
            IAuditLogService auditLogService)
        {
            _stockReceiptService = stockReceiptService;
            _supplierService = supplierService;
            _productService = productService;
            _productVariantService = productVariantService;
            _auditLogService = auditLogService;
        }

        // GET: Admin/StockReceipt
        public ActionResult Index()
        {
            var receipts = _stockReceiptService.GetAll().ToList();
            return View("~/Views/Admin/StockReceipt/Index.cshtml", receipts);
        }

        // GET: Admin/StockReceipt/Details/5
        public ActionResult Details(int id)
        {
            var receipt = _stockReceiptService.GetById(id);
            if (receipt == null)
                return HttpNotFound();

            return View("~/Views/Admin/StockReceipt/Details.cshtml", receipt);
        }

        // GET: Admin/StockReceipt/Create
        public ActionResult Create()
        {
            PopulateCreateViewData();
            return View("~/Views/Admin/StockReceipt/Create.cshtml");
        }

        // POST: Admin/StockReceipt/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            int supplierId,
            string receiptCode,
            string notes,
            bool completeImmediately,
            int[] productIds,
            int?[] variantIds,
            int[] quantities,
            decimal[] unitCosts)
        {
            try
            {
                var details = new List<StockReceiptDetail>();
                if (productIds != null && quantities != null && unitCosts != null)
                {
                    int len = Math.Min(productIds.Length, Math.Min(quantities.Length, unitCosts.Length));
                    for (int i = 0; i < len; i++)
                    {
                        if (productIds[i] <= 0)
                            continue;

                        if (quantities[i] <= 0)
                            throw new ArgumentException($"Dòng hàng #{i + 1} phải có số lượng nhập lớn hơn 0.");

                        if (unitCosts[i] < 0)
                            throw new ArgumentException($"Dòng hàng #{i + 1} có đơn giá nhập âm không hợp lệ.");

                        int? vId = (variantIds != null && i < variantIds.Length) ? variantIds[i] : null;
                        details.Add(new StockReceiptDetail
                        {
                            ProductId = productIds[i],
                            ProductVariantId = vId,
                            Quantity = quantities[i],
                            UnitCost = unitCosts[i]
                        });
                    }
                }

                var receipt = new StockReceipt
                {
                    SupplierId = supplierId,
                    ReceiptCode = receiptCode,
                    Notes = notes,
                    ReceivedByUserId = Session["UserId"] as int?
                };

                var created = _stockReceiptService.CreateReceipt(receipt, details, completeImmediately);
                _auditLogService.Log("StockReceipt", created.Id, "Create", Session["UserId"] as int?, null, null, created.ReceiptCode, Request?.UserHostAddress, $"Tạo phiếu nhập {created.ReceiptCode}");
                TempData["SuccessMessage"] = completeImmediately
                    ? $"Đã tạo và nhập kho thành công phiếu {created.ReceiptCode}."
                    : $"Đã lưu phiếu nháp {created.ReceiptCode}.";
                return RedirectToAction("Details", new { id = created.Id });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                PopulateCreateViewData();
                return View("~/Views/Admin/StockReceipt/Create.cshtml");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Complete(int id)
        {
            try
            {
                var userId = Session["UserId"] as int?;
                _stockReceiptService.CompleteReceipt(id, userId);
                _auditLogService.Log("StockReceipt", id, "Update", userId, "Status", "Draft", "Completed", Request?.UserHostAddress, $"Hoàn tất phiếu nhập kho #{id}");
                TempData["SuccessMessage"] = "Đã hoàn tất phiếu nhập và cập nhật tồn kho.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Cancel(int id)
        {
            try
            {
                _stockReceiptService.CancelReceipt(id);
                _auditLogService.Log("StockReceipt", id, "Update", Session["UserId"] as int?, "Status", null, "Cancelled", Request?.UserHostAddress, $"Hủy phiếu nhập kho #{id}");
                TempData["SuccessMessage"] = "Đã hủy phiếu nhập kho.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Details", new { id });
        }

        private void PopulateCreateViewData()
        {
            ViewBag.Suppliers = _supplierService.GetActiveSuppliers().ToList();
            var products = _productService.GetActiveProducts().OrderBy(p => p.ProductName).ToList();
            ViewBag.Products = products;

            var variantsMap = new Dictionary<int, object>();
            foreach (var p in products)
            {
                var vs = _productVariantService.GetByProductId(p.Id)
                    .Where(v => v.IsActive)
                    .Select(v => new { id = v.Id, label = $"{v.Size} / {v.Color} (Tồn: {v.Stock})" })
                    .ToList();
                variantsMap[p.Id] = vs;
            }
            ViewBag.VariantsJson = JsonConvert.SerializeObject(variantsMap);
            ViewBag.SuggestedCode = "PN-" + DateTime.Now.ToString("yyyyMMdd-HHmm");
        }
    }
}
