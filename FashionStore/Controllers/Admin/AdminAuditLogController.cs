using System;
using System.Linq;
using System.Web.Mvc;
using FashionStore.Filters;
using FashionStore.Services.Interfaces;

namespace FashionStore.Controllers.Admin
{
    [AuthorizeRole("Admin")]
    public class AdminAuditLogController : Controller
    {
        private readonly IAuditLogService _auditLogService;

        public AdminAuditLogController(IAuditLogService auditLogService)
        {
            _auditLogService = auditLogService;
        }

        // GET: AdminAuditLog
        public ActionResult Index(string tableName = null, string actionType = null, int page = 1)
        {
            const int pageSize = 25;
            int totalCount;
            var logs = _auditLogService.GetLogs(tableName, actionType, page, pageSize, out totalCount).ToList();

            ViewBag.TableName = tableName;
            ViewBag.ActionType = actionType;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
            ViewBag.TotalCount = totalCount;

            return View("~/Views/Admin/AuditLog/Index.cshtml", logs);
        }
    }
}
