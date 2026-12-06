using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class PermissionService : IPermissionService
    {
        private readonly IUnitOfWork _unitOfWork;

        private static readonly Tuple<string, string, string, string>[] DefaultPermissions =
        {
            Tuple.Create("Product.View", "Xem danh sách sản phẩm", "Product", "View"),
            Tuple.Create("Product.Create", "Thêm mới sản phẩm", "Product", "Create"),
            Tuple.Create("Product.Edit", "Chỉnh sửa sản phẩm", "Product", "Edit"),
            Tuple.Create("Product.Delete", "Xóa sản phẩm", "Product", "Delete"),
            Tuple.Create("Catalog.Manage", "Quản lý danh mục, thương hiệu, chất liệu, size, màu, bộ sưu tập", "Catalog", "Edit"),
            Tuple.Create("Inventory.Manage", "Quản lý kho, nhà cung cấp và phiếu nhập kho", "Inventory", "Approve"),
            Tuple.Create("Order.View", "Xem đơn hàng", "Order", "View"),
            Tuple.Create("Order.Update", "Cập nhật trạng thái đơn hàng & vận đơn", "Order", "Edit"),
            Tuple.Create("Return.Manage", "Xử lý đổi/trả hàng và hoàn tiền", "Return", "Refund"),
            Tuple.Create("Promotion.Manage", "Quản lý khuyến mãi & mã giảm giá", "Promotion", "Edit"),
            Tuple.Create("User.Manage", "Quản lý tài khoản người dùng", "User", "Edit"),
            Tuple.Create("Review.Manage", "Kiểm duyệt đánh giá và bình luận", "Review", "Approve"),
            Tuple.Create("AuditLog.View", "Xem nhật ký thao tác hệ thống", "Report", "View"),
            Tuple.Create("Permission.Manage", "Quản lý vai trò và phân quyền", "Permission", "Approve")
        };

        public PermissionService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public void EnsureDefaultPermissionsSeeded()
        {
            var existingPerms = _unitOfWork.Permissions.GetAll().ToList();
            var existingNames = new HashSet<string>(existingPerms.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);

            var addedAny = false;
            foreach (var item in DefaultPermissions)
            {
                if (!existingNames.Contains(item.Item1))
                {
                    var perm = new Permission
                    {
                        Name = item.Item1,
                        Description = item.Item2,
                        Module = item.Item3,
                        Action = item.Item4,
                        CreatedDate = DateTime.Now
                    };
                    _unitOfWork.Permissions.Add(perm);
                    addedAny = true;
                }
            }

            if (addedAny)
            {
                _unitOfWork.Complete();
                existingPerms = _unitOfWork.Permissions.GetAll().ToList();
            }

            // Đảm bảo vai trò Admin luôn có đầy đủ quyền mặc định nếu chưa gán
            var adminRole = _unitOfWork.Roles.GetAll()
                .FirstOrDefault(r => string.Equals(r.RoleName, "Admin", StringComparison.OrdinalIgnoreCase));
            if (adminRole != null)
            {
                var adminPermIds = new HashSet<int>(
                    _unitOfWork.RolePermissions.GetByRoleId(adminRole.Id).Select(rp => rp.PermissionId));

                bool assignedAny = false;
                foreach (var p in existingPerms)
                {
                    if (!adminPermIds.Contains(p.Id))
                    {
                        _unitOfWork.RolePermissions.Add(new RolePermission
                        {
                            RoleId = adminRole.Id,
                            PermissionId = p.Id,
                            CreatedDate = DateTime.Now
                        });
                        assignedAny = true;
                    }
                }

                if (assignedAny)
                {
                    _unitOfWork.Complete();
                }
            }
        }

        public IEnumerable<Permission> GetAllPermissions()
        {
            EnsureDefaultPermissionsSeeded();
            return _unitOfWork.Permissions.GetAll()
                .OrderBy(p => p.Module)
                .ThenBy(p => p.Name)
                .ToList();
        }

        public IEnumerable<Role> GetAllRoles()
        {
            return _unitOfWork.Roles.GetAll().OrderBy(r => r.Id).ToList();
        }

        public IEnumerable<int> GetRolePermissionIds(int roleId)
        {
            return _unitOfWork.RolePermissions.GetByRoleId(roleId)
                .Select(rp => rp.PermissionId)
                .ToList();
        }

        public void UpdateRolePermissions(int roleId, IEnumerable<int> permissionIds)
        {
            var role = _unitOfWork.Roles.GetById(roleId);
            if (role == null)
                throw new InvalidOperationException("Vai trò không tồn tại.");

            var selectedIds = new HashSet<int>((permissionIds ?? Enumerable.Empty<int>()).Where(id => id > 0));

            // Bảo vệ quyền quản trị phân quyền đối với Admin
            if (string.Equals(role.RoleName, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                var managePerm = _unitOfWork.Permissions.GetByName("Permission.Manage");
                if (managePerm != null)
                {
                    selectedIds.Add(managePerm.Id);
                }
            }

            var current = _unitOfWork.RolePermissions.GetByRoleId(roleId).ToList();
            if (current.Any())
            {
                _unitOfWork.RolePermissions.RemoveRange(current);
            }

            foreach (var pid in selectedIds)
            {
                _unitOfWork.RolePermissions.Add(new RolePermission
                {
                    RoleId = roleId,
                    PermissionId = pid,
                    CreatedDate = DateTime.Now
                });
            }

            _unitOfWork.Complete();
        }

        public Role CreateRole(string roleName, string description)
        {
            if (string.IsNullOrWhiteSpace(roleName))
                throw new ArgumentException("Tên vai trò không được để trống.");

            var normalized = roleName.Trim();
            if (_unitOfWork.Roles.GetAll().Any(r => string.Equals(r.RoleName, normalized, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Vai trò này đã tồn tại.");

            var role = new Role
            {
                RoleName = normalized,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
            };

            _unitOfWork.Roles.Add(role);
            _unitOfWork.Complete();
            return role;
        }

        public bool HasPermission(string roleName, string permissionName)
        {
            if (string.IsNullOrWhiteSpace(roleName) || string.IsNullOrWhiteSpace(permissionName))
                return false;

            if (string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase))
                return true;

            var role = _unitOfWork.Roles.GetAll()
                .FirstOrDefault(r => string.Equals(r.RoleName, roleName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (role == null)
                return false;

            return _unitOfWork.RolePermissions.GetByRoleId(role.Id)
                .Any(rp => rp.Permission != null && string.Equals(rp.Permission.Name, permissionName.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
