using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IProductCollectionRepository : IRepository<ProductCollection>
    {
        IEnumerable<ProductCollection> GetByCollectionId(int collectionId);
    }
}
