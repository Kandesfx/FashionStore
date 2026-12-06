using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IPaymentRepository : IRepository<Payment>
    {
        bool ExistsByTransactionId(string transactionId);
        Payment GetByTransactionId(string transactionId);
        IEnumerable<Payment> GetByOrderId(int orderId);
    }
}
