using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class CollectionRepository : Repository<Collection>, ICollectionRepository
    {
        public CollectionRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Collection> GetActiveCollections()
        {
            return _dbSet
                .AsNoTracking()
                .Include(c => c.ProductCollections)
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ThenByDescending(c => c.CreatedDate)
                .ToList();
        }

        public Collection GetWithProducts(int id)
        {
            return _dbSet
                .Include(c => c.ProductCollections.Select(pc => pc.Product.Brand))
                .Include(c => c.ProductCollections.Select(pc => pc.Product.Category))
                .FirstOrDefault(c => c.Id == id);
        }
    }
}
