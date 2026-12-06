using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IStockReceiptRepository : IRepository<StockReceipt>
    {
        StockReceipt GetByIdWithDetails(int id);
        IEnumerable<StockReceipt> GetAllWithSupplier();
        bool CodeExists(string receiptCode);
    }
}
