using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IStockReceiptService
    {
        IEnumerable<StockReceipt> GetAll();
        StockReceipt GetById(int id);
        StockReceipt CreateReceipt(StockReceipt receipt, List<StockReceiptDetail> details, bool completeImmediately = true);
        void CompleteReceipt(int receiptId, int? userId = null);
        void CancelReceipt(int receiptId);
    }
}
