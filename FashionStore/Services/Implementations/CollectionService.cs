using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class CollectionService : ICollectionService
    {
        private readonly IUnitOfWork _unitOfWork;

        public CollectionService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Collection> GetAll()
        {
            return _unitOfWork.Collections.Query(asNoTracking: true)
                .Include(c => c.ProductCollections)
                .OrderBy(c => c.DisplayOrder)
                .ThenByDescending(c => c.CreatedDate)
                .ToList();
        }

        public IEnumerable<Collection> GetActiveCollections()
        {
            return _unitOfWork.Collections.GetActiveCollections();
        }

        public Collection GetById(int id)
        {
            return _unitOfWork.Collections.GetWithProducts(id);
        }

        public IEnumerable<int> GetCollectionProductIds(int collectionId)
        {
            return _unitOfWork.ProductCollections.GetByCollectionId(collectionId)
                .Select(pc => pc.ProductId)
                .ToList();
        }

        public IEnumerable<Product> GetProductsInCollection(int collectionId)
        {
            var collection = _unitOfWork.Collections.GetWithProducts(collectionId);
            if (collection == null || collection.ProductCollections == null)
                return Enumerable.Empty<Product>();

            return collection.ProductCollections
                .OrderBy(pc => pc.DisplayOrder)
                .Where(pc => pc.Product != null && pc.Product.IsActive)
                .Select(pc => pc.Product)
                .ToList();
        }

        public void Create(Collection collection, IEnumerable<int> productIds)
        {
            if (collection == null)
                throw new ArgumentNullException(nameof(collection));

            if (string.IsNullOrWhiteSpace(collection.Name))
                throw new ArgumentException("Tên bộ sưu tập không được để trống.");

            collection.Name = collection.Name.Trim();
            collection.Slug = string.IsNullOrWhiteSpace(collection.Slug)
                ? GenerateSlug(collection.Name)
                : collection.Slug.Trim();
            collection.CreatedDate = DateTime.Now;
            collection.UpdatedDate = null;

            using (var tx = _unitOfWork.BeginTransaction())
            {
                _unitOfWork.Collections.Add(collection);
                _unitOfWork.Complete();

                SyncProductCollections(collection.Id, productIds);
                tx.Commit();
            }
        }

        public void Update(Collection collection, IEnumerable<int> productIds)
        {
            if (collection == null)
                throw new ArgumentNullException(nameof(collection));

            var existing = _unitOfWork.Collections.GetById(collection.Id);
            if (existing == null)
                throw new InvalidOperationException("Bộ sưu tập không tồn tại.");

            if (string.IsNullOrWhiteSpace(collection.Name))
                throw new ArgumentException("Tên bộ sưu tập không được để trống.");

            existing.Name = collection.Name.Trim();
            existing.Description = collection.Description;
            existing.ImageUrl = collection.ImageUrl;
            existing.Slug = string.IsNullOrWhiteSpace(collection.Slug)
                ? GenerateSlug(collection.Name)
                : collection.Slug.Trim();
            existing.DisplayOrder = collection.DisplayOrder;
            existing.IsActive = collection.IsActive;
            existing.UpdatedDate = DateTime.Now;

            using (var tx = _unitOfWork.BeginTransaction())
            {
                _unitOfWork.Collections.Update(existing);
                _unitOfWork.Complete();

                SyncProductCollections(existing.Id, productIds);
                tx.Commit();
            }
        }

        public void Delete(int id)
        {
            var existing = _unitOfWork.Collections.GetById(id);
            if (existing == null)
                throw new InvalidOperationException("Bộ sưu tập không tồn tại.");

            var links = _unitOfWork.ProductCollections.GetByCollectionId(id).ToList();
            if (links.Any())
            {
                _unitOfWork.ProductCollections.RemoveRange(links);
            }

            _unitOfWork.Collections.Remove(existing);
            _unitOfWork.Complete();
        }

        private void SyncProductCollections(int collectionId, IEnumerable<int> productIds)
        {
            var oldLinks = _unitOfWork.ProductCollections.GetByCollectionId(collectionId).ToList();
            if (oldLinks.Any())
            {
                _unitOfWork.ProductCollections.RemoveRange(oldLinks);
            }

            var distinctIds = (productIds ?? Enumerable.Empty<int>()).Where(id => id > 0).Distinct().ToList();
            int order = 1;
            foreach (var productId in distinctIds)
            {
                _unitOfWork.ProductCollections.Add(new ProductCollection
                {
                    CollectionId = collectionId,
                    ProductId = productId,
                    DisplayOrder = order++,
                    CreatedDate = DateTime.Now
                });
            }

            _unitOfWork.Complete();
        }

        private static string GenerateSlug(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return "collection";

            return text.Trim().ToLowerInvariant().Replace(" ", "-");
        }
    }
}
