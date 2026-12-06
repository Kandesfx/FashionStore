using System.Linq;
using System.Web.Mvc;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers
{
    public class CollectionController : Controller
    {
        private readonly ICollectionService _collectionService;

        public CollectionController(ICollectionService collectionService)
        {
            _collectionService = collectionService;
        }

        // GET: Collection
        public ActionResult Index()
        {
            var collections = _collectionService.GetActiveCollections().ToList();
            return View(collections);
        }

        // GET: Collection/Details/5
        public ActionResult Details(int id)
        {
            var collection = _collectionService.GetById(id);
            if (collection == null || !collection.IsActive)
                return HttpNotFound();

            ViewBag.Products = _collectionService.GetProductsInCollection(id).ToList();
            return View(collection);
        }
    }
}
