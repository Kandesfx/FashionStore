using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class AddressRepository : Repository<Address>, IAddressRepository
    {
        public AddressRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Address> GetByUserId(int userId)
        {
            return _dbSet
                .AsNoTracking()
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedDate)
                .ToList();
        }

        public Address GetDefaultByUserId(int userId)
        {
            return _dbSet
                .FirstOrDefault(a => a.UserId == userId && a.IsDefault)
                ?? _dbSet.Where(a => a.UserId == userId).OrderBy(a => a.Id).FirstOrDefault();
        }
    }
}
