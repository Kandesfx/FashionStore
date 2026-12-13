using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FashionStore.Services.Implementations
{
    public class CategoryService : ICategoryService
    {
        private readonly ICategoryRepository _categoryRepository;
        private readonly IProductRepository _productRepository;
        private readonly IUnitOfWork _unitOfWork;

        public CategoryService(ICategoryRepository categoryRepository, IProductRepository productRepository, IUnitOfWork unitOfWork)
        {
            _categoryRepository = categoryRepository;
            _productRepository = productRepository;
            _unitOfWork = unitOfWork;
        }

        public Category GetById(int id)
        {
            return _categoryRepository.GetById(id);
        }

        public IEnumerable<Category> GetAll()
        {
            return _categoryRepository.GetAll();
        }

        public IEnumerable<Category> GetActiveCategories()
        {
            return _categoryRepository.Query(asNoTracking: true)
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.CategoryName)
                .ToList();
        }

        public IEnumerable<Category> GetRootCategories()
        {
            return _categoryRepository.Query(asNoTracking: true)
                .Where(c => c.IsActive && !c.ParentCategoryId.HasValue)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.CategoryName)
                .ToList();
        }

        public IEnumerable<Category> GetSubCategories(int parentCategoryId)
        {
            return _categoryRepository.Query(asNoTracking: true)
                .Where(c => c.IsActive && c.ParentCategoryId == parentCategoryId)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.CategoryName)
                .ToList();
        }

        public void Add(Category category)
        {
            if (category == null)
                throw new ArgumentNullException(nameof(category));

            if (string.IsNullOrWhiteSpace(category.CategoryName))
                throw new ArgumentException("Tên danh mục không được để trống");

            category.CategoryName = category.CategoryName.Trim();

            var duplicate = _categoryRepository.Query(asNoTracking: true)
                .Any(c => c.CategoryName.Equals(category.CategoryName, StringComparison.OrdinalIgnoreCase));
            if (duplicate)
                throw new InvalidOperationException("Tên danh mục này đã tồn tại.");

            if (category.ParentCategoryId.HasValue)
            {
                var parent = _categoryRepository.GetById(category.ParentCategoryId.Value);
                if (parent == null)
                    throw new InvalidOperationException("Danh mục cha không tồn tại.");
                if (parent.ParentCategoryId.HasValue)
                    throw new InvalidOperationException("Hệ thống chỉ hỗ trợ tối đa 2 cấp danh mục.");
            }

            if (string.IsNullOrWhiteSpace(category.Slug))
                category.Slug = GenerateSlug(category.CategoryName);

            category.CreatedDate = DateTime.Now;
            _categoryRepository.Add(category);
            _unitOfWork.Complete();
        }

        public void Update(Category category)
        {
            if (category == null)
                throw new ArgumentNullException(nameof(category));

            var existingCategory = _categoryRepository.GetById(category.Id);
            if (existingCategory == null)
                throw new InvalidOperationException("Danh mục không tồn tại");

            if (string.IsNullOrWhiteSpace(category.CategoryName))
                throw new ArgumentException("Tên danh mục không được để trống");

            var trimmedName = category.CategoryName.Trim();
            var duplicate = _categoryRepository.Query(asNoTracking: true)
                .Any(c => c.Id != category.Id && c.CategoryName.Equals(trimmedName, StringComparison.OrdinalIgnoreCase));
            if (duplicate)
                throw new InvalidOperationException("Tên danh mục đã được sử dụng.");

            if (category.ParentCategoryId.HasValue)
            {
                if (category.ParentCategoryId.Value == category.Id)
                    throw new InvalidOperationException("Danh mục không thể tự làm danh mục cha của chính mình");

                var parent = _categoryRepository.GetById(category.ParentCategoryId.Value);
                if (parent == null)
                    throw new InvalidOperationException("Danh mục cha không tồn tại.");

                if (parent.ParentCategoryId.HasValue)
                    throw new InvalidOperationException("Hệ thống chỉ hỗ trợ tối đa 2 cấp danh mục (không thể chọn danh mục con làm cha).");

                if (_categoryRepository.Exists(c => c.ParentCategoryId == category.Id))
                    throw new InvalidOperationException("Danh mục này đang có danh mục con nên không thể chuyển thành danh mục cấp 2.");
            }

            if (existingCategory.IsActive && !category.IsActive)
            {
                if (_categoryRepository.Exists(c => c.ParentCategoryId == category.Id && c.IsActive))
                    throw new InvalidOperationException("Không thể tắt danh mục đang có danh mục con hoạt động.");

                if (GetProductCount(category.Id) > 0)
                    throw new InvalidOperationException("Không thể tắt danh mục đang có sản phẩm hoạt động.");
            }

            existingCategory.CategoryName = trimmedName;
            existingCategory.Description = category.Description;
            existingCategory.ImageUrl = category.ImageUrl;
            existingCategory.ParentCategoryId = category.ParentCategoryId;
            existingCategory.Slug = string.IsNullOrWhiteSpace(category.Slug) ? GenerateSlug(trimmedName) : category.Slug.Trim();
            existingCategory.MetaTitle = category.MetaTitle;
            existingCategory.MetaDescription = category.MetaDescription;
            existingCategory.DisplayOrder = category.DisplayOrder;
            existingCategory.IsActive = category.IsActive;
            existingCategory.UpdatedDate = DateTime.Now;

            _categoryRepository.Update(existingCategory);
            _unitOfWork.Complete();
        }

        public void Delete(int id)
        {
            var category = _categoryRepository.GetById(id);
            if (category == null)
                throw new InvalidOperationException("Danh mục không tồn tại");

            if (_categoryRepository.Exists(c => c.ParentCategoryId == id && c.IsActive))
                throw new InvalidOperationException("Không thể xóa danh mục đang có danh mục con");

            // Check if category has products
            var productCount = GetProductCount(id);
            if (productCount > 0)
                throw new InvalidOperationException("Không thể xóa danh mục đang có sản phẩm");

            // Soft delete
            category.IsActive = false;
            category.UpdatedDate = DateTime.Now;
            _categoryRepository.Update(category);
            _unitOfWork.Complete();
        }

        public int GetProductCount(int categoryId)
        {
            return _productRepository.Count(p => p.CategoryId == categoryId && p.IsActive);
        }

        private static string GenerateSlug(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var normalized = text.Trim().Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            var slug = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
            slug = Regex.Replace(slug, @"[^a-z0-9\s-]", string.Empty);
            slug = Regex.Replace(slug, @"\s+", "-").Trim('-');
            return slug;
        }
    }
}

