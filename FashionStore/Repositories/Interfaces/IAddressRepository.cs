using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IAddressRepository : IRepository<Address>
    {
        IEnumerable<Address> GetByUserId(int userId);
        Address GetDefaultByUserId(int userId);
    }
}
