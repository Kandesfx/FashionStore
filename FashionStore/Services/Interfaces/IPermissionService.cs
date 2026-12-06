using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IPermissionService
    {
        IEnumerable<Permission> GetAllPermissions();
        IEnumerable<Role> GetAllRoles();
        IEnumerable<int> GetRolePermissionIds(int roleId);
        void UpdateRolePermissions(int roleId, IEnumerable<int> permissionIds);
        Role CreateRole(string roleName, string description);
        bool HasPermission(string roleName, string permissionName);
        void EnsureDefaultPermissionsSeeded();
    }
}
