using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface ICollectionRepository : IRepository<Collection>
    {
        IEnumerable<Collection> GetActiveCollections();
        Collection GetWithProducts(int id);
    }
}
