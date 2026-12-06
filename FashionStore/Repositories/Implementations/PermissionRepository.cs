using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class PermissionRepository : Repository<Permission>, IPermissionRepository
    {
        public PermissionRepository(ApplicationDbContext context) : base(context)
        {
        }

        public Permission GetByName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return null;

            return _dbSet.FirstOrDefault(p => p.Name == name);
        }
    }
}
