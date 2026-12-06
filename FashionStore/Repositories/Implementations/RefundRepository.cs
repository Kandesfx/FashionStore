using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class RefundRepository : Repository<Refund>, IRefundRepository
    {
        public RefundRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Refund> GetByOrderId(int orderId)
        {
            return _dbSet
                .Include(r => r.ProcessedBy)
                .Where(r => r.OrderId == orderId)
                .OrderByDescending(r => r.CreatedDate)
                .ToList();
        }

        public IEnumerable<Refund> GetAllWithDetails()
        {
            return _dbSet
                .Include(r => r.Order.User)
                .Include(r => r.ProcessedBy)
                .OrderByDescending(r => r.CreatedDate)
                .ToList();
        }
    }
}
