using System;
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
}
