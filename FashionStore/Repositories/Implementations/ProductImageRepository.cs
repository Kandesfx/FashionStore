using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class ProductImageRepository : Repository<ProductImage>, IProductImageRepository
    {
        public ProductImageRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<ProductImage> GetByProductId(int productId)
        {
            return _dbSet
                .AsNoTracking()
                .Where(pi => pi.ProductId == productId)
                .OrderByDescending(pi => pi.IsPrimary)
                .ThenBy(pi => pi.DisplayOrder)
                .ToList();
        }
    }
}
