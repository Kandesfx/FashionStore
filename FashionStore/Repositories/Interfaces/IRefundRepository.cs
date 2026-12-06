using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IRefundRepository : IRepository<Refund>
    {
        IEnumerable<Refund> GetByOrderId(int orderId);
        IEnumerable<Refund> GetAllWithDetails();
    }
}
