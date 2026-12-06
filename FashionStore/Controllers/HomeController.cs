using System.Linq;
using System.Web.Mvc;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    public class HomeController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly ICollectionService _collectionService;

        public HomeController(
            IProductService productService,
            ICategoryService categoryService,
            ICollectionService collectionService)
        {
            _productService = productService;
            _categoryService = categoryService;
            _collectionService = collectionService;
        }

        public ActionResult Index()
        {
            var featuredProducts = _productService.GetFeaturedProducts(8);
            var latestProducts = _productService.GetLatestProducts(8);
            var categories = _categoryService.GetActiveCategories();
            var collections = _collectionService.GetActiveCollections().Take(3).ToList();

            ViewBag.FeaturedProducts = featuredProducts;
            ViewBag.LatestProducts = latestProducts;
            ViewBag.Categories = categories;
            ViewBag.Collections = collections;

            return View();
        }

        [ChildActionOnly]
        public ActionResult CategoryMenu(bool isMobile = false)
        {
            var categories = _categoryService.GetActiveCategories()
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Id)
                .ToList();

            ViewBag.IsMobile = isMobile;
            return PartialView("~/Views/Shared/_CategoryMenu.cshtml", categories);
        }

        public ActionResult About()
        {
            ViewBag.Message = "Your application description page.";

            return View();
        }

        public ActionResult Contact()
        {
            ViewBag.Message = "Your contact page.";

            return View();
        }
    }
}

