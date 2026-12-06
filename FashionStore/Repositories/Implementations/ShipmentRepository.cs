using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class ShipmentRepository : Repository<Shipment>, IShipmentRepository
    {
        public ShipmentRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Shipment> GetByOrderId(int orderId)
        {
            return _dbSet
                .Where(s => s.OrderId == orderId)
                .OrderByDescending(s => s.CreatedDate)
                .ToList();
        }
    }
}
