using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IAuditLogService
    {
        void Log(string tableName, int recordId, string action, int? userId, string fieldName = null, string oldValue = null, string newValue = null, string ipAddress = null, string notes = null);
        IEnumerable<AuditLog> GetLogs(string tableName, string action, int page, int pageSize, out int totalCount);
    }
}
