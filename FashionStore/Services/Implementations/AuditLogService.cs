using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class AuditLogService : IAuditLogService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AuditLogService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public void Log(
            string tableName,
            int recordId,
            string action,
            int? userId,
            string fieldName = null,
            string oldValue = null,
            string newValue = null,
            string ipAddress = null,
            string notes = null)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(tableName) || string.IsNullOrWhiteSpace(action))
                    return;

                var entry = new AuditLog
                {
                    TableName = tableName.Trim(),
                    RecordId = recordId,
                    Action = action.Trim(),
                    FieldName = string.IsNullOrWhiteSpace(fieldName) ? null : fieldName.Trim(),
                    OldValue = oldValue,
                    NewValue = newValue,
                    UserId = userId,
                    IpAddress = string.IsNullOrWhiteSpace(ipAddress) ? null : ipAddress.Trim(),
                    Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
                    CreatedDate = DateTime.Now
                };

                _unitOfWork.AuditLogs.Add(entry);
                _unitOfWork.Complete();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AuditLog skipped: {ex.Message}");
            }
        }

        public IEnumerable<AuditLog> GetLogs(string tableName, string action, int page, int pageSize, out int totalCount)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 25;

            var query = _unitOfWork.AuditLogs.Query(asNoTracking: true)
                .Include(al => al.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tableName))
            {
                var table = tableName.Trim();
                query = query.Where(al => al.TableName == table);
            }

            if (!string.IsNullOrWhiteSpace(action))
            {
                var act = action.Trim();
                query = query.Where(al => al.Action == act);
            }

            totalCount = query.Count();

            return query
                .OrderByDescending(al => al.CreatedDate)
                .ThenByDescending(al => al.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();
        }
    }
}
