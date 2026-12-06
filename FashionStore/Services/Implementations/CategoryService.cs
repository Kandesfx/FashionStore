using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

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

            if (category.ParentCategoryId.HasValue && category.ParentCategoryId.Value == category.Id)
                throw new InvalidOperationException("Danh mục không thể tự làm danh mục cha của chính mình");

            existingCategory.CategoryName = category.CategoryName?.Trim();
            existingCategory.Description = category.Description;
            existingCategory.ImageUrl = category.ImageUrl;
            existingCategory.ParentCategoryId = category.ParentCategoryId;
            existingCategory.Slug = category.Slug;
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
    }
}

