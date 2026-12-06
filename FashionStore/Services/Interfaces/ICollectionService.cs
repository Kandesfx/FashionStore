using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface ICollectionService
    {
        IEnumerable<Collection> GetAll();
        IEnumerable<Collection> GetActiveCollections();
        Collection GetById(int id);
        IEnumerable<int> GetCollectionProductIds(int collectionId);
        IEnumerable<Product> GetProductsInCollection(int collectionId);
        void Create(Collection collection, IEnumerable<int> productIds);
        void Update(Collection collection, IEnumerable<int> productIds);
        void Delete(int id);
    }
}
