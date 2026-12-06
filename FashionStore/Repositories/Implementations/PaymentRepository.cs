using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class PaymentRepository : Repository<Payment>, IPaymentRepository
    {
        public PaymentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public bool ExistsByTransactionId(string transactionId)
        {
            if (string.IsNullOrWhiteSpace(transactionId))
                return false;

            return _dbSet.Any(p => p.TransactionId == transactionId);
        }

        public Payment GetByTransactionId(string transactionId)
        {
            if (string.IsNullOrWhiteSpace(transactionId))
                return null;

            return _dbSet.FirstOrDefault(p => p.TransactionId == transactionId);
        }

        public IEnumerable<Payment> GetByOrderId(int orderId)
        {
            return _dbSet
                .Where(p => p.OrderId == orderId)
                .OrderByDescending(p => p.CreatedDate)
                .ToList();
        }
    }
}
