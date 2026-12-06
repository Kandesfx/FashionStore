using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class SizeRepository : Repository<Size>, ISizeRepository
    {
        public SizeRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Size> GetActiveSizes(string sizeGroup = null)
        {
            var query = _dbSet.AsNoTracking().Where(s => s.IsActive);
            if (!string.IsNullOrWhiteSpace(sizeGroup))
            {
                query = query.Where(s => s.SizeGroup == sizeGroup);
            }

            return query
                .OrderBy(s => s.DisplayOrder)
                .ThenBy(s => s.SizeCode)
                .ToList();
        }

        public Size GetByCodeAndGroup(string sizeCode, string sizeGroup)
        {
            if (string.IsNullOrWhiteSpace(sizeCode))
                return null;

            var code = sizeCode.Trim().ToLower();
            if (string.IsNullOrWhiteSpace(sizeGroup))
                return _dbSet.FirstOrDefault(s => s.SizeCode.ToLower() == code);

            var group = sizeGroup.Trim().ToLower();
            return _dbSet.FirstOrDefault(s => s.SizeCode.ToLower() == code && s.SizeGroup.ToLower() == group);
        }
    }
}
