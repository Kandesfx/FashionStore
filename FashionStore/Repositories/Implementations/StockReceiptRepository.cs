using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class StockReceiptRepository : Repository<StockReceipt>, IStockReceiptRepository
    {
        public StockReceiptRepository(ApplicationDbContext context) : base(context)
        {
        }

        public StockReceipt GetByIdWithDetails(int id)
        {
            return _dbSet
                .Include(sr => sr.Supplier)
                .Include(sr => sr.ReceivedBy)
                .Include(sr => sr.Details)
                .Include("Details.Product")
                .Include("Details.ProductVariant")
                .FirstOrDefault(sr => sr.Id == id);
        }

        public IEnumerable<StockReceipt> GetAllWithSupplier()
        {
            return _dbSet
                .AsNoTracking()
                .Include(sr => sr.Supplier)
                .Include(sr => sr.ReceivedBy)
                .OrderByDescending(sr => sr.ReceiptDate)
                .ToList();
        }

        public bool CodeExists(string receiptCode)
        {
            if (string.IsNullOrWhiteSpace(receiptCode))
                return false;

            var code = receiptCode.Trim().ToLower();
            return _dbSet.Any(sr => sr.ReceiptCode.ToLower() == code);
        }
    }
}
