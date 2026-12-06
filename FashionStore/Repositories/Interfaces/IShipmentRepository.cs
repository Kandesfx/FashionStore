using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IShipmentRepository : IRepository<Shipment>
    {
        IEnumerable<Shipment> GetByOrderId(int orderId);
    }
}
