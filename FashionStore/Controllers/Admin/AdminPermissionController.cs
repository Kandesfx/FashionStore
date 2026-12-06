using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminPermissionController : Controller
    {
        private readonly IPermissionService _permissionService;
        private readonly IAuditLogService _auditLogService;

        public AdminPermissionController(
            IPermissionService permissionService,
            IAuditLogService auditLogService)
        {
            _permissionService = permissionService;
            _auditLogService = auditLogService;
        }

        // GET: AdminPermission
        public ActionResult Index(int? roleId = null)
        {
            var permissions = _permissionService.GetAllPermissions().ToList();
            var roles = _permissionService.GetAllRoles().ToList();
            var selectedRole = roleId.HasValue
                ? roles.FirstOrDefault(r => r.Id == roleId.Value)
                : roles.FirstOrDefault();

            ViewBag.Roles = roles;
            ViewBag.Permissions = permissions;
            ViewBag.SelectedRole = selectedRole;
            ViewBag.SelectedPermissionIds = selectedRole != null
                ? _permissionService.GetRolePermissionIds(selectedRole.Id).ToList()
                : new System.Collections.Generic.List<int>();

            return View("~/Views/Admin/Permission/Index.cshtml");
        }

        // POST: AdminPermission/SaveRolePermissions
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SaveRolePermissions(int roleId, int[] permissionIds = null)
        {
            try
            {
                _permissionService.UpdateRolePermissions(roleId, permissionIds);
                _auditLogService.Log("RolePermission", roleId, "Update", Session["UserId"] as int?, null, null, string.Join(",", permissionIds ?? new int[0]), Request?.UserHostAddress, $"Cập nhật phân quyền cho vai trò #{roleId}");
                TempData["SuccessMessage"] = "Đã lưu phân quyền cho vai trò thành công.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction("Index", new { roleId });
        }

        // POST: AdminPermission/CreateRole
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateRole(string roleName, string description)
        {
            try
            {
                var role = _permissionService.CreateRole(roleName, description);
                _auditLogService.Log("Role", role.Id, "Create", Session["UserId"] as int?, null, null, role.RoleName, Request?.UserHostAddress, $"Tạo vai trò mới {role.RoleName}");
                TempData["SuccessMessage"] = $"Đã tạo vai trò '{role.RoleName}'.";
                return RedirectToAction("Index", new { roleId = role.Id });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction("Index");
            }
        }
    }
}
