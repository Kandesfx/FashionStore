using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class ReturnRepository : Repository<Return>, IReturnRepository
    {
        public ReturnRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Return> GetByOrderId(int orderId)
        {
            return _dbSet
                .Include(r => r.ProcessedBy)
                .Where(r => r.OrderId == orderId)
                .OrderByDescending(r => r.RequestedDate)
                .ToList();
        }

        public IEnumerable<Return> GetByUserId(int userId)
        {
            return _dbSet
                .Include(r => r.Order)
                .Where(r => r.Order.UserId == userId)
                .OrderByDescending(r => r.RequestedDate)
                .ToList();
        }

        public IEnumerable<Return> GetAllWithDetails()
        {
            return _dbSet
                .Include(r => r.Order.User)
                .Include(r => r.ProcessedBy)
                .OrderByDescending(r => r.RequestedDate)
                .ToList();
        }

        public Return GetWithDetails(int id)
        {
            return _dbSet
                .Include(r => r.Order.User)
                .Include(r => r.Order.OrderDetails.Select(od => od.Product))
                .Include(r => r.ProcessedBy)
                .FirstOrDefault(r => r.Id == id);
        }
    }
}
