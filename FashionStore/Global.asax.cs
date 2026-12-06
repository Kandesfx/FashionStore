using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Routing;
using FashionStore.Data;

namespace FashionStore
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(System.Web.Optimization.BundleTable.Bundles);
            // Unity is initialized by UnityMvcActivator

            // Khởi tạo trước DbContext để tránh race-condition khi EF build model lần đầu
            // lỗi "The context cannot be used while the model is being created" trên web nhiều request song song
            using (var db = new ApplicationDbContext())
            {
                db.Database.Initialize(false);
                EnsureDatabaseSchemaUpToDate(db);
            }
        }

        private static void EnsureDatabaseSchemaUpToDate(ApplicationDbContext db)
        {
            try
            {
                var migrationFiles = new[]
                {
                    "~/Migrations/002_Add_OrderDetail_ProductVariant.sql",
                    "~/Migrations/003_Standardize_Fashion_Catalog_And_Constraints.sql",
                    "~/Migrations/004_Seed_Permissions_Collections_And_PostSales.sql"
                };

                foreach (var virtualPath in migrationFiles)
                {
                    var fullPath = HttpContext.Current?.Server?.MapPath(virtualPath);
                    if (string.IsNullOrEmpty(fullPath) || !File.Exists(fullPath))
                        continue;

                    var script = File.ReadAllText(fullPath);
                    var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
                    foreach (var batch in batches)
                    {
                        var sql = batch.Trim();
                        if (string.IsNullOrEmpty(sql))
                            continue;

                        try
                        {
                            db.Database.ExecuteSqlCommand(sql);
                        }
                        catch (Exception batchEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"Migration batch skipped ({virtualPath}): {batchEx.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"EnsureDatabaseSchemaUpToDate skipped: {ex.Message}");
            }
        }
    }
}
