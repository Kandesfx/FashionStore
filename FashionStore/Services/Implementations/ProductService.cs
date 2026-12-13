using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepository;
        private readonly IUnitOfWork _unitOfWork;

        public ProductService(IProductRepository productRepository, IUnitOfWork unitOfWork)
        {
            _productRepository = productRepository;
            _unitOfWork = unitOfWork;
        }

        public Product GetById(int id)
        {
            return _productRepository.GetById(id);
        }

        public IEnumerable<Product> GetAll()
        {
            return _productRepository.GetAll();
        }

        public IEnumerable<Product> GetActiveProducts()
        {
            return _productRepository.Find(p => p.IsActive);
        }

        public void Add(Product product)
        {
            if (product == null)
                throw new ArgumentNullException(nameof(product));

            if (string.IsNullOrWhiteSpace(product.ProductName))
                throw new ArgumentException("Tên sản phẩm không được để trống");

            if (product.Price < 0)
                throw new ArgumentException("Giá sản phẩm phải >= 0");

            if (product.DiscountPrice.HasValue && (product.DiscountPrice.Value < 0 || product.DiscountPrice.Value >= product.Price))
                throw new ArgumentException("Giá khuyến mãi phải >= 0 và nhỏ hơn giá gốc.");

            if (product.Stock < 0)
                throw new ArgumentException("Tồn kho không được âm.");

            _productRepository.Add(product);
            _unitOfWork.Complete();
        }

        public void Update(Product product)
        {
            if (product == null)
                throw new ArgumentNullException(nameof(product));

            var existingProduct = _productRepository.GetById(product.Id);
            if (existingProduct == null)
                throw new InvalidOperationException("Sản phẩm không tồn tại");

            if (string.IsNullOrWhiteSpace(product.ProductName))
                throw new ArgumentException("Tên sản phẩm không được để trống");

            if (product.Price < 0)
                throw new ArgumentException("Giá sản phẩm phải >= 0");

            if (product.DiscountPrice.HasValue && (product.DiscountPrice.Value < 0 || product.DiscountPrice.Value >= product.Price))
                throw new ArgumentException("Giá khuyến mãi phải >= 0 và nhỏ hơn giá gốc.");

            if (product.Stock < 0)
                throw new ArgumentException("Tồn kho không được âm.");

            existingProduct.ProductName = product.ProductName;
            existingProduct.Description = product.Description;
            existingProduct.Price = product.Price;
            existingProduct.DiscountPrice = product.DiscountPrice;
            existingProduct.CostPrice = product.CostPrice;
            existingProduct.CategoryId = product.CategoryId;
            existingProduct.BrandId = product.BrandId;
            existingProduct.MaterialId = product.MaterialId;
            existingProduct.TargetGender = product.TargetGender;
            existingProduct.Season = product.Season;
            existingProduct.SKU = product.SKU;
            existingProduct.Slug = product.Slug;
            existingProduct.LowStockThreshold = product.LowStockThreshold;
            existingProduct.ImageUrl = product.ImageUrl;
            existingProduct.Detail1 = product.Detail1;
            existingProduct.Detail2 = product.Detail2;
            existingProduct.Stock = product.Stock;
            existingProduct.Featured = product.Featured;
            existingProduct.IsActive = product.IsActive;
            existingProduct.UpdatedDate = DateTime.Now;

            _productRepository.Update(existingProduct);
            _unitOfWork.Complete();
        }

        public void Delete(int id)
        {
            var product = _productRepository.GetById(id);
            if (product == null)
                throw new InvalidOperationException("Sản phẩm không tồn tại");

            // Soft delete
            product.IsActive = false;
            _productRepository.Update(product);
            _unitOfWork.Complete();
        }

        public IEnumerable<Product> GetFeaturedProducts(int count = 8)
        {
            return _productRepository.Query(asNoTracking: true)
                .Where(p => p.Featured && p.IsActive)
                .OrderByDescending(p => p.CreatedDate)
                .Take(count)
                .ToList();
        }

        public IEnumerable<Product> GetLatestProducts(int count = 8)
        {
            return _productRepository.Query(asNoTracking: true)
                .Where(p => p.IsActive)
                .OrderByDescending(p => p.CreatedDate)
                .Take(count)
                .ToList();
        }

        public IEnumerable<Product> GetProductsByCategory(int categoryId)
        {
            return _productRepository.Query(asNoTracking: true)
                .Where(p => p.CategoryId == categoryId && p.IsActive)
                .ToList();
        }

        public IEnumerable<Product> SearchProducts(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return GetActiveProducts();

            var term = searchTerm.Trim().ToLower();
            return _productRepository.Query(asNoTracking: true)
                .Where(p => p.IsActive &&
                    (p.ProductName.ToLower().Contains(term) ||
                     (p.Description != null && p.Description.ToLower().Contains(term))))
                .ToList();
        }

        public IEnumerable<Product> SearchProductsLive(string searchTerm, int limit = 5)
        {
            if (string.IsNullOrWhiteSpace(searchTerm) || _productRepository == null)
                return Enumerable.Empty<Product>();

            var term = searchTerm.Trim().ToLower();

            try
            {
                return _productRepository.Query(asNoTracking: true)
                    .Where(p => p.IsActive && p.ProductName != null && p.ProductName.ToLower().Contains(term))
                    .OrderByDescending(p => p.CreatedDate)
                    .Take(limit)
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in SearchProductsLive: {ex.Message}");
                return Enumerable.Empty<Product>();
            }
        }

        public IEnumerable<Product> GetProductsWithPaging(int page, int pageSize, out int totalCount)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var query = _productRepository.Query(asNoTracking: true).Include(p => p.Category).Where(p => p.IsActive);
            totalCount = query.Count();

            return query
                .OrderByDescending(p => p.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        public IEnumerable<Product> GetAllProductsWithPaging(int page, int pageSize, out int totalCount)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var query = _productRepository.Query(asNoTracking: true).Include(p => p.Category);
            totalCount = query.Count();

            return query
                .OrderByDescending(p => p.CreatedDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }

        public IEnumerable<Product> FilterProducts(int? categoryId, decimal? minPrice, decimal? maxPrice, bool? featured)
        {
            var query = _productRepository.Query(asNoTracking: true).Include(p => p.Category).Where(p => p.IsActive);

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (minPrice.HasValue)
                query = query.Where(p => (p.DiscountPrice ?? p.Price) >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => (p.DiscountPrice ?? p.Price) <= maxPrice.Value);

            if (featured.HasValue)
                query = query.Where(p => p.Featured == featured.Value);

            return query.OrderByDescending(p => p.CreatedDate).ToList();
        }

        public IEnumerable<Product> FilterCatalog(
            int? categoryId,
            int? brandId,
            int? materialId,
            string targetGender,
            int? sizeId,
            int? colorId,
            decimal? minPrice,
            decimal? maxPrice,
            string keyword,
            string sortBy,
            int page,
            int pageSize,
            out int totalCount)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 12;

            var query = _productRepository.Query(asNoTracking: true)
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.Material)
                .Where(p => p.IsActive);

            if (categoryId.HasValue)
            {
                var subCatIds = _unitOfWork.Categories.Query(asNoTracking: true)
                    .Where(c => c.ParentCategoryId == categoryId.Value && c.IsActive)
                    .Select(c => c.Id)
                    .ToList();
                subCatIds.Add(categoryId.Value);
                query = query.Where(p => subCatIds.Contains(p.CategoryId));
            }

            if (brandId.HasValue)
                query = query.Where(p => p.BrandId == brandId.Value);

            if (materialId.HasValue)
                query = query.Where(p => p.MaterialId == materialId.Value);

            if (!string.IsNullOrWhiteSpace(targetGender))
            {
                var gender = targetGender.Trim();
                query = query.Where(p => p.TargetGender == gender);
            }

            if (sizeId.HasValue || colorId.HasValue)
            {
                query = query.Where(p => p.ProductVariants.Any(v =>
                    v.IsActive &&
                    v.Stock > 0 &&
                    (!sizeId.HasValue || v.SizeId == sizeId.Value) &&
                    (!colorId.HasValue || v.ColorId == colorId.Value)));
            }

            if (minPrice.HasValue)
                query = query.Where(p => (p.DiscountPrice ?? p.Price) >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => (p.DiscountPrice ?? p.Price) <= maxPrice.Value);

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var term = keyword.Trim().ToLower();
                query = query.Where(p =>
                    p.ProductName.ToLower().Contains(term) ||
                    (p.Description != null && p.Description.ToLower().Contains(term)) ||
                    (p.SKU != null && p.SKU.ToLower().Contains(term)));
            }

            switch (sortBy)
            {
                case "price-asc":
                    query = query.OrderBy(p => p.DiscountPrice ?? p.Price);
                    break;
                case "price-desc":
                    query = query.OrderByDescending(p => p.DiscountPrice ?? p.Price);
                    break;
                case "name-asc":
                    query = query.OrderBy(p => p.ProductName);
                    break;
                case "name-desc":
                    query = query.OrderByDescending(p => p.ProductName);
                    break;
                default:
                    query = query.OrderByDescending(p => p.CreatedDate);
                    break;
            }

            totalCount = query.Count();
            return query.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        }

        public bool CheckStock(int productId, int quantity)
        {
            var product = GetById(productId);
            return product != null && product.Stock >= quantity;
        }

        public void UpdateStock(int productId, int quantity)
        {
            var product = GetById(productId);
            if (product == null)
                throw new InvalidOperationException("Sản phẩm không tồn tại");

            if (product.Stock < quantity)
                throw new InvalidOperationException("Số lượng tồn kho không đủ");

            product.Stock -= quantity;
            _productRepository.Update(product);
            _unitOfWork.Complete();
        }

        public IEnumerable<ProductVariant> GetVariantsByProductId(int productId)
        {
            return _unitOfWork.ProductVariants.GetByProductId(productId);
        }

        public ProductVariant GetVariantById(int variantId)
        {
            return _unitOfWork.ProductVariants.GetById(variantId);
        }
    }
}

