using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IRolePermissionRepository : IRepository<RolePermission>
    {
        IEnumerable<RolePermission> GetByRoleId(int roleId);
    }
}
