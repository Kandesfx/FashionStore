using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IReturnRepository : IRepository<Return>
    {
        IEnumerable<Return> GetByOrderId(int orderId);
        IEnumerable<Return> GetByUserId(int userId);
        IEnumerable<Return> GetAllWithDetails();
        Return GetWithDetails(int id);
    }
}
