using System;
using System.Globalization;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Routing;

namespace FashionStore
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(System.Web.Optimization.BundleTable.Bundles);
            ModelBinders.Binders.Add(typeof(decimal), new InvariantDecimalModelBinder());
            ModelBinders.Binders.Add(typeof(decimal?), new InvariantDecimalModelBinder());
            // Unity is initialized by UnityMvcActivator
            // Database sử dụng kết nối EF6 Designer from Database (eFashionStoreEntities -> Models/FashionStoreModel.edmx)
        }

        protected void Application_PostAuthorizeRequest()
        {
            var appRelativePath = HttpContext.Current?.Request?.AppRelativeCurrentExecutionFilePath;
            if (!string.IsNullOrEmpty(appRelativePath) &&
                appRelativePath.StartsWith("~/api", StringComparison.OrdinalIgnoreCase))
            {
                HttpContext.Current.SetSessionStateBehavior(System.Web.SessionState.SessionStateBehavior.Required);
            }
        }
    }

    public class InvariantDecimalModelBinder : IModelBinder
    {
        public object BindModel(ControllerContext controllerContext, ModelBindingContext bindingContext)
        {
            var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (valueResult == null)
                return null;

            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);
            var raw = (valueResult.AttemptedValue ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (bindingContext.ModelType == typeof(decimal?))
                    return null;

                bindingContext.ModelState.AddModelError(bindingContext.ModelName, "Giá trị không hợp lệ.");
                return null;
            }

            decimal parsed;
            if (raw.Contains(".") && !raw.Contains(","))
            {
                if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out parsed))
                    return parsed;
            }
            else if (raw.Contains(",") && !raw.Contains("."))
            {
                if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out parsed))
                    return parsed;
            }
            else
            {
                if (decimal.TryParse(raw, NumberStyles.Number, CultureInfo.CurrentCulture, out parsed) ||
                    decimal.TryParse(raw, NumberStyles.Number, CultureInfo.InvariantCulture, out parsed))
                    return parsed;
            }

            bindingContext.ModelState.AddModelError(bindingContext.ModelName, "Số không hợp lệ.");
            return null;
        }
    }
}
