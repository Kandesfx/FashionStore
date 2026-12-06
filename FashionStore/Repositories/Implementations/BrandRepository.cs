using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class BrandRepository : Repository<Brand>, IBrandRepository
    {
        public BrandRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Brand> GetActiveBrands()
        {
            return _dbSet
                .AsNoTracking()
                .Where(b => b.IsActive)
                .OrderBy(b => b.DisplayOrder)
                .ThenBy(b => b.BrandName)
                .ToList();
        }

        public Brand GetBySlug(string slug)
        {
            if (string.IsNullOrWhiteSpace(slug))
                return null;

            return _dbSet.FirstOrDefault(b => b.Slug == slug);
        }

        public bool NameExists(string brandName, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(brandName))
                return false;

            var normalized = brandName.Trim().ToLower();
            return _dbSet.Any(b => b.BrandName.ToLower() == normalized && (!excludeId.HasValue || b.Id != excludeId.Value));
        }
    }
}
