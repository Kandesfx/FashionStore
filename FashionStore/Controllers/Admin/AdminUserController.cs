using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Models.Entities;
using FashionStore.Models.ViewModels;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminUserController : Controller
    {
        private readonly IUserService _userService;
        private readonly FashionStore.Repositories.Interfaces.IRoleRepository _roleRepository;
        private readonly IAuditLogService _auditLogService;

        public AdminUserController(
            IUserService userService,
            FashionStore.Repositories.Interfaces.IRoleRepository roleRepository,
            IAuditLogService auditLogService)
        {
            _userService = userService;
            _roleRepository = roleRepository;
            _auditLogService = auditLogService;
        }

        // GET: Admin/User
        public ActionResult Index(int page = 1)
        {
            var users = _userService.GetAll().OrderByDescending(u => u.CreatedDate).ToList();
            
            int pageSize = 10;
            int totalCount = users.Count;
            var pagedUsers = users.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.Users = pagedUsers;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)System.Math.Ceiling(totalCount / (double)pageSize);

            return View("~/Views/Admin/User/Index.cshtml");
        }

        // GET: Admin/User/Details/5
        public ActionResult Details(int id)
        {
            var user = _userService.GetById(id);
            if (user == null)
            {
                return HttpNotFound();
            }
            return View("~/Views/Admin/User/Details.cshtml", user);
        }

        // GET: Admin/User/Edit/5
        public ActionResult Edit(int id)
        {
            var user = _userService.GetById(id);
            if (user == null)
            {
                return HttpNotFound();
            }

            var model = new AdminEditUserViewModel
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Phone = user.Phone,
                Address = user.Address,
                RoleId = user.RoleId,
                IsActive = user.IsActive
            };

            ViewBag.Roles = _roleRepository.GetAll();
            return View("~/Views/Admin/User/Edit.cshtml", model);
        }

        // POST: Admin/User/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(AdminEditUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Roles = _roleRepository.GetAll();
                return View("~/Views/Admin/User/Edit.cshtml", model);
            }

            try
            {
                var existingUser = _userService.GetById(model.Id);
                if (existingUser == null)
                {
                    return HttpNotFound();
                }

                var currentUserId = Session["UserId"] != null ? (int)Session["UserId"] : 0;
                if (existingUser.Id == currentUserId && !model.IsActive)
                {
                    ModelState.AddModelError("", "Không thể tự vô hiệu hóa tài khoản Admin đang đăng nhập.");
                    ViewBag.Roles = _roleRepository.GetAll();
                    return View("~/Views/Admin/User/Edit.cshtml", model);
                }

                if (existingUser.Id == currentUserId && model.RoleId != existingUser.RoleId)
                {
                    ModelState.AddModelError("RoleId", "Không thể tự thay đổi vai trò của tài khoản Admin đang đăng nhập.");
                    ViewBag.Roles = _roleRepository.GetAll();
                    return View("~/Views/Admin/User/Edit.cshtml", model);
                }

                var adminRole = _roleRepository.GetAll()
                    .FirstOrDefault(r => string.Equals(r.RoleName, "Admin", StringComparison.OrdinalIgnoreCase));
                if (adminRole != null && existingUser.RoleId == adminRole.Id)
                {
                    bool leavingAdmin = !model.IsActive || model.RoleId != adminRole.Id;
                    if (leavingAdmin)
                    {
                        var otherActiveAdmins = _userService.GetAll()
                            .Count(u => u.Id != existingUser.Id && u.IsActive && u.RoleId == adminRole.Id);
                        if (otherActiveAdmins == 0)
                        {
                            ModelState.AddModelError("", "Không thể khóa hoặc hạ quyền Admin hoạt động cuối cùng của hệ thống.");
                            ViewBag.Roles = _roleRepository.GetAll();
                            return View("~/Views/Admin/User/Edit.cshtml", model);
                        }
                    }
                }

                var userByEmail = _userService.GetByEmail(model.Email);
                if (userByEmail != null && userByEmail.Id != existingUser.Id)
                {
                    ModelState.AddModelError("Email", "Email này đã được sử dụng bởi tài khoản khác.");
                    ViewBag.Roles = _roleRepository.GetAll();
                    return View("~/Views/Admin/User/Edit.cshtml", model);
                }

                existingUser.FullName = model.FullName;
                existingUser.Phone = model.Phone;
                existingUser.Address = model.Address;
                existingUser.Email = model.Email;
                existingUser.RoleId = model.RoleId;
                existingUser.IsActive = model.IsActive;

                _userService.Add(existingUser);
                _auditLogService.Log("User", existingUser.Id, "Update", Session["UserId"] as int?, "Role/Status", null, $"RoleId={existingUser.RoleId}, IsActive={existingUser.IsActive}", Request?.UserHostAddress, $"Cập nhật người dùng {existingUser.Username}");
                TempData["SuccessMessage"] = "Cập nhật người dùng thành công.";
                return RedirectToAction("Index");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                ViewBag.Roles = _roleRepository.GetAll();
                return View("~/Views/Admin/User/Edit.cshtml", model);
            }
        }

        // GET: Admin/User/Delete/5
        public ActionResult Delete(int id)
        {
            var user = _userService.GetById(id);
            if (user == null)
            {
                return HttpNotFound();
            }
            return View("~/Views/Admin/User/Delete.cshtml", user);
        }

        // POST: Admin/User/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            try
            {
                var currentUserId = Session["UserId"] != null ? (int)Session["UserId"] : 0;
                if (id == currentUserId)
                {
                    ModelState.AddModelError("", "Không thể tự vô hiệu hóa tài khoản Admin đang đăng nhập.");
                    var selfUser = _userService.GetById(id);
                    return View("~/Views/Admin/User/Delete.cshtml", selfUser);
                }

                var user = _userService.GetById(id);
                if (user != null)
                {
                    var adminRole = _roleRepository.GetAll()
                        .FirstOrDefault(r => string.Equals(r.RoleName, "Admin", StringComparison.OrdinalIgnoreCase));
                    if (adminRole != null && user.RoleId == adminRole.Id)
                    {
                        var otherActiveAdmins = _userService.GetAll()
                            .Count(u => u.Id != user.Id && u.IsActive && u.RoleId == adminRole.Id);
                        if (otherActiveAdmins == 0)
                        {
                            ModelState.AddModelError("", "Không thể vô hiệu hóa tài khoản Admin hoạt động cuối cùng của hệ thống.");
                            return View("~/Views/Admin/User/Delete.cshtml", user);
                        }
                    }

                    user.IsActive = false;
                    _userService.Add(user);
                    _auditLogService.Log("User", id, "Delete", Session["UserId"] as int?, "IsActive", "True", "False", Request?.UserHostAddress, $"Vô hiệu hóa người dùng {user.Username}");
                    TempData["SuccessMessage"] = "Đã vô hiệu hóa người dùng thành công.";
                }
                return RedirectToAction("Index");
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                var user = _userService.GetById(id);
                return View("~/Views/Admin/User/Delete.cshtml", user);
            }
        }
    }
}

