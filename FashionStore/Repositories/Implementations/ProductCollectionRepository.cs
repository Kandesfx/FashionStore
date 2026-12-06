using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class ProductCollectionRepository : Repository<ProductCollection>, IProductCollectionRepository
    {
        public ProductCollectionRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<ProductCollection> GetByCollectionId(int collectionId)
        {
            return _dbSet
                .Where(pc => pc.CollectionId == collectionId)
                .OrderBy(pc => pc.DisplayOrder)
                .ToList();
        }
    }
}
