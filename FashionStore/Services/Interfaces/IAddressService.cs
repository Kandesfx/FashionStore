using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IAddressService
    {
        IEnumerable<Address> GetByUserId(int userId);
        Address GetById(int id, int userId);
        Address GetDefaultAddress(int userId);
        void Create(Address address);
        void Update(Address address, int userId);
        void Delete(int id, int userId);
        void SetDefault(int id, int userId);
    }
}
