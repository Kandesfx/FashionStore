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
    [RoutePrefix("api/categories")]
    public class CategoriesApiController : ApiController
    {
        private readonly ICategoryService _categoryService;

        public CategoriesApiController(ICategoryService categoryService = null)
        {
            if (categoryService == null)
            {
                try
                {
                    var resolver = GlobalConfiguration.Configuration.DependencyResolver;
                    categoryService = (ICategoryService)resolver?.GetService(typeof(ICategoryService));
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error resolving ICategoryService: {ex.Message}");
                }
            }

            _categoryService = categoryService;
        }

        // GET: api/categories
        [HttpGet]
        [Route("")]
        public IHttpActionResult GetCategories(bool includeInactive = false)
        {
            try
            {
                var categories = (includeInactive
                    ? _categoryService.GetAll()
                    : _categoryService.GetActiveCategories())
                    .OrderBy(c => c.DisplayOrder)
                    .ThenBy(c => c.Id)
                    .ToList();

                var result = categories.Select(c => new
                {
                    id = c.Id,
                    categoryName = c.CategoryName,
                    slug = c.Slug,
                    description = c.Description,
                    parentCategoryId = c.ParentCategoryId,
                    displayOrder = c.DisplayOrder,
                    isActive = c.IsActive,
                    children = categories
                        .Where(sub => sub.ParentCategoryId == c.Id)
                        .Select(sub => new
                        {
                            id = sub.Id,
                            categoryName = sub.CategoryName,
                            slug = sub.Slug
                        })
                        .ToList()
                });

                return Ok(new
                {
                    success = true,
                    data = result,
                    message = "Lấy danh sách danh mục thành công"
                });
            }
            catch (Exception ex)
            {
                return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, ex.Message));
            }
        }

        // GET: api/categories/{id}
        [HttpGet]
        [Route("{id:int}")]
        public IHttpActionResult GetCategory(int id)
        {
            try
            {
                var category = _categoryService.GetById(id);
                if (category == null)
                {
                    return Content(HttpStatusCode.NotFound, new { success = false, message = $"Không tìm thấy danh mục #{id}." });
                }

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = category.Id,
                        categoryName = category.CategoryName,
                        slug = category.Slug,
                        description = category.Description,
                        parentCategoryId = category.ParentCategoryId,
                        displayOrder = category.DisplayOrder,
                        isActive = category.IsActive
                    },
                    message = "Lấy thông tin danh mục thành công"
                });
            }
            catch (Exception ex)
            {
                return ResponseMessage(Request.CreateErrorResponse(HttpStatusCode.InternalServerError, ex.Message));
            }
        }

        // POST: api/categories
        [HttpPost]
        [Route("")]
        public IHttpActionResult CreateCategory([FromBody] CategoryApiRequest request)
        {
            var authCheck = RequireAdmin();
            if (authCheck != null)
                return authCheck;

            if (request == null || !ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Dữ liệu danh mục không hợp lệ.", errors });
            }

            try
            {
                var category = new Category
                {
                    CategoryName = request.CategoryName.Trim(),
                    Slug = request.Slug?.Trim(),
                    Description = request.Description,
                    ParentCategoryId = request.ParentCategoryId,
                    DisplayOrder = request.DisplayOrder,
                    IsActive = request.IsActive
                };

                _categoryService.Add(category);

                return Content(HttpStatusCode.Created, new
                {
                    success = true,
                    data = new
                    {
                        id = category.Id,
                        categoryName = category.CategoryName,
                        slug = category.Slug,
                        parentCategoryId = category.ParentCategoryId,
                        displayOrder = category.DisplayOrder,
                        isActive = category.IsActive
                    },
                    message = "Tạo danh mục thành công"
                });
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = ex.Message });
            }
        }

        // PUT: api/categories/{id}
        [HttpPut]
        [Route("{id:int}")]
        public IHttpActionResult UpdateCategory(int id, [FromBody] CategoryApiRequest request)
        {
            var authCheck = RequireAdmin();
            if (authCheck != null)
                return authCheck;

            if (request == null || !ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .ToList();
                return Content(HttpStatusCode.BadRequest, new { success = false, message = "Dữ liệu cập nhật không hợp lệ.", errors });
            }

            try
            {
                var category = _categoryService.GetById(id);
                if (category == null)
                {
                    return Content(HttpStatusCode.NotFound, new { success = false, message = $"Không tìm thấy danh mục #{id}." });
                }

                category.CategoryName = request.CategoryName.Trim();
                category.Slug = request.Slug?.Trim();
                category.Description = request.Description;
                category.ParentCategoryId = request.ParentCategoryId;
                category.DisplayOrder = request.DisplayOrder;
                category.IsActive = request.IsActive;

                _categoryService.Update(category);

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        id = category.Id,
                        categoryName = category.CategoryName,
                        slug = category.Slug,
                        parentCategoryId = category.ParentCategoryId,
                        displayOrder = category.DisplayOrder,
                        isActive = category.IsActive
                    },
                    message = $"Cập nhật danh mục #{id} thành công"
                });
            }
            catch (Exception ex)
            {
                return Content(HttpStatusCode.BadRequest, new { success = false, message = ex.Message });
            }
        }

        // DELETE: api/categories/{id}
        [HttpDelete]
        [Route("{id:int}")]
        public IHttpActionResult DeleteCategory(int id)
        {
            var authCheck = RequireAdmin();
            if (authCheck != null)
                return authCheck;

            try
            {
                var category = _categoryService.GetById(id);
                if (category == null)
                {
                    return Content(HttpStatusCode.NotFound, new { success = false, message = $"Không tìm thấy danh mục #{id}." });
                }

                _categoryService.Delete(id);

                return Ok(new
                {
                    success = true,
                    id = id,
                    message = $"Xóa (ngừng kích hoạt) danh mục #{id} thành công"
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
    }
}
