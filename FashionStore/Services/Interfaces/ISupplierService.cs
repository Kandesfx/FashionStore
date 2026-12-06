using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface ISupplierService
    {
        Supplier GetById(int id);
        IEnumerable<Supplier> GetAll();
        IEnumerable<Supplier> GetActiveSuppliers();
        void Add(Supplier supplier);
        void Update(Supplier supplier);
        void Delete(int id);
    }
}
