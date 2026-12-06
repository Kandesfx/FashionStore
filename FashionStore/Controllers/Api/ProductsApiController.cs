using FashionStore.Models.Entities;
using FashionStore.Models.ViewModels;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Web;
using System.Web.Http;

namespace FashionStore.Controllers.Api
{
    [RoutePrefix("api/products")]
    public class ProductsApiController : ApiController
    {
        private readonly IProductService _productService;

        public ProductsApiController(IProductService productService = null)
        {
            if (productService == null)
            {
                try
                {
                    var resolver = GlobalConfiguration.Configuration.DependencyResolver;
                    productService = (IProductService)resolver?.GetService(typeof(IProductService));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error resolving IProductService: {ex.Message}");
                }
            }

            _productService = productService;
        }

        // GET: api/products
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetProducts(
            int? categoryId = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            bool? featured = null,
            int page = 1,
            int pageSize = 12)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 12;
                if (pageSize > 100) pageSize = 100;

                IEnumerable<Product> products;

                if (categoryId.HasValue || minPrice.HasValue || maxPrice.HasValue || featured.HasValue)
                {
                    products = _productService
                        .FilterProducts(categoryId, minPrice, maxPrice, featured)
                        .Skip((page - 1) * pageSize)
                        .Take(pageSize);
                }
                else
                {
                    int totalCount;
                    products = _productService.GetProductsWithPaging(page, pageSize, out totalCount);
                }

                var result = products.Select(p => new
                {
                    id = p.Id,
                    productName = p.ProductName,
                    description = p.Description,
                    price = p.Price,
                    discountPrice = p.DiscountPrice,
                    finalPrice = p.FinalPrice,
                    categoryId = p.CategoryId,
                    categoryName = p.Category?.CategoryName,
                    imageUrl = p.ImageUrl,
                    stock = p.Stock,
                    featured = p.Featured,
                    createdDate = p.CreatedDate
                });

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Lấy danh sách sản phẩm thành công"
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetProducts: {ex}");
                return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        // GET: api/products/{id}
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetProduct(int id)
        {
            try
            {
                var product = _productService.GetById(id);
                if (product == null)
                {
                    return NotFound();
                }

                var result = new
                {
                    id = product.Id,
                    productName = product.ProductName,
                    description = product.Description,
                    price = product.Price,
                    discountPrice = product.DiscountPrice,
                    finalPrice = product.FinalPrice,
                    categoryId = product.CategoryId,
                    categoryName = product.Category?.CategoryName,
                    imageUrl = product.ImageUrl,
                    stock = product.Stock,
                    featured = product.Featured,
                    createdDate = product.CreatedDate
                };

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Lấy thông tin sản phẩm thành công"
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetProduct: {ex}");
                return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        // GET: api/products/category/{categoryId}
        [HttpGet]
        [Route("category/{categoryId}")]
        public IHttpActionResult GetProductsByCategory(int categoryId)
        {
            try
            {
                var products = _productService.GetProductsByCategory(categoryId);
                var result = products.Select(p => new
                {
                    id = p.Id,
                    productName = p.ProductName,
                    price = p.Price,
                    discountPrice = p.DiscountPrice,
                    finalPrice = p.FinalPrice,
                    imageUrl = p.ImageUrl,
                    stock = p.Stock
                });

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Lấy sản phẩm theo danh mục thành công"
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetProductsByCategory: {ex}");
                return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        // GET: api/products/featured
        [HttpGet]
        [Route("featured")]
        public IHttpActionResult GetFeaturedProducts(int count = 8)
        {
            try
            {
                var products = _productService.GetFeaturedProducts(count);
                var result = products.Select(p => new
                {
                    id = p.Id,
                    productName = p.ProductName,
                    price = p.Price,
                    discountPrice = p.DiscountPrice,
                    finalPrice = p.FinalPrice,
                    imageUrl = p.ImageUrl
                });

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Lấy sản phẩm nổi bật thành công"
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in GetFeaturedProducts: {ex}");
                return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        // GET: api/products/search/live
        [HttpGet]
        [Route("search/live")]
        public IHttpActionResult SearchLive(string keyword, int limit = 5)
        {
            try
            {
                if (_productService == null)
                {
                    return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "ProductService is not available"));
                }

                if (string.IsNullOrWhiteSpace(keyword))
                {
                    return Ok(new
                    {
                        success = true,
                        data = new List<object>(),
                        message = "Vui lòng nhập từ khóa tìm kiếm"
                    });
                }

                var products = _productService.SearchProductsLive(keyword, limit);
                var result = products.Select(p => new
                {
                    id = p.Id,
                    productName = p.ProductName ?? string.Empty,
                    price = p.Price,
                    discountPrice = p.DiscountPrice,
                    finalPrice = p.FinalPrice,
                    imageUrl = p.ImageUrl ?? string.Empty,
                    hasDiscount = p.DiscountPrice.HasValue && p.DiscountPrice.Value < p.Price
                }).ToList();

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Tìm kiếm thành công"
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in SearchLive: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Inner Exception: {ex.InnerException.Message}");
                }
                return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."));
            }
        }

        // POST: api/products
        [HttpPost]
        [Route("")]
        public IHttpActionResult CreateProduct([FromBody] ProductApiRequest request)
        {
            var authCheck = RequireAdmin();
            if (authCheck != null)
                return authCheck;

            if (request == null)
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Dữ liệu sản phẩm không hợp lệ." });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Dữ liệu không hợp lệ.", errors });
            }

            try
            {
                var product = new Product
                {
                    ProductName = request.ProductName.Trim(),
                    Description = request.Description,
                    Price = request.Price,
                    DiscountPrice = request.DiscountPrice,
                    CostPrice = request.CostPrice,
                    CategoryId = request.CategoryId,
                    BrandId = request.BrandId,
                    MaterialId = request.MaterialId,
                    TargetGender = request.TargetGender,
                    Season = request.Season,
                    SKU = request.SKU,
                    ImageUrl = string.IsNullOrWhiteSpace(request.ImageUrl) ? "/Image/default-product.jpg" : request.ImageUrl.Trim(),
                    Detail1 = request.Detail1,
                    Detail2 = request.Detail2,
                    Stock = request.Stock,
                    Featured = request.Featured,
                    IsActive = request.IsActive,
                    CreatedDate = DateTime.Now
                };

                _productService.Add(product);

                return Content(HttpStatusCode.Created, new
                {
                    success = true,
                    data = MapProductSummary(product),
                    message = "Tạo sản phẩm thành công"
                });
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = ex.Message });
            }
        }

        // PUT: api/products/{id}
        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult UpdateProduct(int id, [FromBody] ProductApiRequest request)
        {
            var authCheck = RequireAdmin();
            if (authCheck != null)
                return authCheck;

            if (request == null)
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Dữ liệu cập nhật không hợp lệ." });
            }

            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Dữ liệu không hợp lệ.", errors });
            }

            try
            {
                var existing = _productService.GetById(id);
                if (existing == null)
                {
                    return Content(HttpStatusCode.NotFound, new { success = false, message = $"Không tìm thấy sản phẩm #{id}." });
                }

                existing.ProductName = request.ProductName.Trim();
                existing.Description = request.Description;
                existing.Price = request.Price;
                existing.DiscountPrice = request.DiscountPrice;
                existing.CostPrice = request.CostPrice;
                existing.CategoryId = request.CategoryId;
                existing.BrandId = request.BrandId;
                existing.MaterialId = request.MaterialId;
                existing.TargetGender = request.TargetGender;
                existing.Season = request.Season;
                existing.SKU = request.SKU;
                if (!string.IsNullOrWhiteSpace(request.ImageUrl))
                    existing.ImageUrl = request.ImageUrl.Trim();
                existing.Detail1 = request.Detail1;
                existing.Detail2 = request.Detail2;
                existing.Stock = request.Stock;
                existing.Featured = request.Featured;
                existing.IsActive = request.IsActive;
                existing.UpdatedDate = DateTime.Now;

                _productService.Update(existing);

                return Ok(new
                {
                    success = true,
                    data = MapProductSummary(existing),
                    message = $"Cập nhật sản phẩm #{id} thành công"
                });
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = ex.Message });
            }
        }

        // DELETE: api/products/{id}
        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult DeleteProduct(int id)
        {
            var authCheck = RequireAdmin();
            if (authCheck != null)
                return authCheck;

            try
            {
                var existing = _productService.GetById(id);
                if (existing == null)
                {
                    return Content(HttpStatusCode.NotFound, new { success = false, message = $"Không tìm thấy sản phẩm #{id}." });
                }

                _productService.Delete(id);

                return Ok(new
                {
                    success = true,
                    id = id,
                    message = $"Xóa (ngừng kích hoạt) sản phẩm #{id} thành công"
                });
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = ex.Message });
            }
        }

        private IHttpActionResult RequireAdmin()
        {
            var session = HttpContext.Current?.Session;
            if (session == null || session["UserId"] == null)
            {
                return Content(HttpStatusCode.Unauthorized, new
                {
                    success = false,
                    message = "Vui lòng đăng nhập tài khoản Quản trị (Admin) để thực hiện thao tác ghi dữ liệu."
                });
            }

            var role = session["Role"]?.ToString();
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return Content(HttpStatusCode.Forbidden, new
                {
                    success = false,
                    message = "Bạn không có quyền Quản trị (Admin) để thực hiện thao tác này."
                });
            }

            return null;
        }

        private static object MapProductSummary(Product product)
        {
            return new
            {
                id = product.Id,
                productName = product.ProductName,
                sku = product.SKU,
                price = product.Price,
                discountPrice = product.DiscountPrice,
                finalPrice = product.FinalPrice,
                categoryId = product.CategoryId,
                imageUrl = product.ImageUrl,
                stock = product.Stock,
                featured = product.Featured,
                isActive = product.IsActive,
                createdDate = product.CreatedDate
            };
        }
    }
}

