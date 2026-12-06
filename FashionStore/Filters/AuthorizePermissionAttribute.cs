using System;
using System.Web;
using System.Web.Mvc;
using FashionStore.Services.Interfaces;

namespace FashionStore.Filters
{
    public class AuthorizePermissionAttribute : AuthorizeAttribute
    {
        private readonly string _permissionName;

        public AuthorizePermissionAttribute(string permissionName)
        {
            _permissionName = permissionName;
        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (httpContext == null || httpContext.Session == null || httpContext.Session["UserId"] == null)
                return false;

            var roleName = httpContext.Session["Role"]?.ToString();
            if (string.IsNullOrWhiteSpace(roleName))
                return false;

            if (string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase))
                return true;

            var permissionService = DependencyResolver.Current.GetService<IPermissionService>();
            return permissionService != null && permissionService.HasPermission(roleName, _permissionName);
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Session == null || filterContext.HttpContext.Session["UserId"] == null)
            {
                filterContext.Result = new RedirectResult("~/Account/Login");
            }
            else
            {
                filterContext.Result = new ViewResult
                {
                    ViewName = "Unauthorized"
                };
            }
        }
    }
}
