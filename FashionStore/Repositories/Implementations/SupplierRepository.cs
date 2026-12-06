using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class SupplierRepository : Repository<Supplier>, ISupplierRepository
    {
        public SupplierRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Supplier> GetActiveSuppliers()
        {
            return _dbSet
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.SupplierName)
                .ToList();
        }

        public bool CodeExists(string supplierCode, int? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(supplierCode))
                return false;

            var code = supplierCode.Trim().ToLower();
            return _dbSet.Any(s => s.SupplierCode.ToLower() == code && (!excludeId.HasValue || s.Id != excludeId.Value));
        }
    }
}
