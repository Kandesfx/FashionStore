using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminApiTesterController : Controller
    {
        private readonly ICategoryService _categoryService;

        public AdminApiTesterController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // GET: Admin/ApiTester
        public ActionResult Index()
        {
            ViewBag.Categories = _categoryService.GetActiveCategories()
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Id)
                .ToList();
            return View("~/Views/Admin/ApiTester/Index.cshtml");
        }
    }
}
