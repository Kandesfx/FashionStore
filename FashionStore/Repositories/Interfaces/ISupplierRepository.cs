using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface ISupplierRepository : IRepository<Supplier>
    {
        IEnumerable<Supplier> GetActiveSuppliers();
        bool CodeExists(string supplierCode, int? excludeId = null);
    }
}
