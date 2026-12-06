using FashionStore.Models.Entities;

namespace FashionStore.Repositories.Interfaces
{
    public interface IPermissionRepository : IRepository<Permission>
    {
        Permission GetByName(string name);
    }
}
