using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IShipmentService
    {
        IEnumerable<Shipment> GetAll();
        IEnumerable<Shipment> GetByOrderId(int orderId);
        Shipment SaveShipment(int orderId, string shippingCompany, string trackingNumber, string status, decimal shippingFee, string notes);
    }
}
