using System;
using System.Web;
using System.Web.Mvc;

namespace FashionStore.Filters
{
    public class AuthorizeRoleAttribute : AuthorizeAttribute
    {
        private readonly string[] _allowedRoles;

        public AuthorizeRoleAttribute(params string[] allowedRoles)
        {
            _allowedRoles = allowedRoles;
        }

        protected override bool AuthorizeCore(HttpContextBase httpContext)
        {
            if (httpContext == null || httpContext.Session == null || httpContext.Session["UserId"] == null)
                return false;

            var session = httpContext.Session;

            var userRole = session["Role"]?.ToString();
            if (string.IsNullOrEmpty(userRole))
                return false;

            foreach (var role in _allowedRoles)
            {
                if (userRole.Equals(role, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
        {
            if (filterContext.HttpContext.Session == null || filterContext.HttpContext.Session["UserId"] == null)
            {
                var rawUrl = filterContext.HttpContext.Request?.RawUrl;
                var loginUrl = string.IsNullOrEmpty(rawUrl)
                    ? "~/Account/Login"
                    : "~/Account/Login?returnUrl=" + HttpUtility.UrlEncode(rawUrl);
                filterContext.Result = new RedirectResult(loginUrl);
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

