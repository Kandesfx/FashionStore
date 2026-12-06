using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class MaterialRepository : Repository<Material>, IMaterialRepository
    {
        public MaterialRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Material> GetActiveMaterials()
        {
            return _dbSet
                .AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => m.MaterialName)
                .ToList();
        }

        public bool NameExists(string materialName, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(materialName))
                return false;

            var normalized = materialName.Trim().ToLower();
            return _dbSet.Any(m => m.MaterialName.ToLower() == normalized && (!excludeId.HasValue || m.Id != excludeId.Value));
        }
    }
}
