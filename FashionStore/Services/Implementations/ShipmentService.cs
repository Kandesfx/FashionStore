using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class ShipmentService : IShipmentService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ShipmentService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Shipment> GetAll()
        {
            return _unitOfWork.Shipments.GetAll().OrderByDescending(s => s.CreatedDate).ToList();
        }

        public IEnumerable<Shipment> GetByOrderId(int orderId)
        {
            return _unitOfWork.Shipments.GetByOrderId(orderId);
        }

        public Shipment SaveShipment(int orderId, string shippingCompany, string trackingNumber, string status, decimal shippingFee, string notes)
        {
            var order = _unitOfWork.Orders.GetById(orderId);
            if (order == null)
                throw new InvalidOperationException("Đơn hàng không tồn tại.");

            if (string.Equals(order.Status, "Cancelled", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(order.Status, "Failed", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Không thể tạo hoặc cập nhật vận đơn cho đơn hàng đã hủy hoặc thanh toán thất bại.");
            }

            var validStatuses = new[] { "Pending", "Packed", "Shipped", "InTransit", "Delivered", "Failed" };
            var normalizedStatus = string.IsNullOrWhiteSpace(status) ? "Pending" : status.Trim();
            if (!validStatuses.Contains(normalizedStatus))
                throw new ArgumentException("Trạng thái vận chuyển không hợp lệ.");

            if (shippingFee < 0)
                throw new ArgumentException("Phí vận chuyển không hợp lệ.");

            var shipment = _unitOfWork.Shipments.GetByOrderId(orderId).FirstOrDefault();
            var now = DateTime.Now;
            bool isNew = shipment == null;

            if (!isNew && string.Equals(shipment.Status, "Delivered", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(normalizedStatus, "Delivered", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Vận đơn đã giao thành công, không thể chuyển sang trạng thái khác.");
            }

            if (isNew)
            {
                shipment = new Shipment
                {
                    OrderId = orderId,
                    ShippingAddress = order.ShippingAddress,
                    RecipientName = order.RecipientName ?? order.User?.FullName,
                    RecipientPhone = order.RecipientPhone ?? order.User?.Phone,
                    CreatedDate = now
                };
            }

            shipment.ShippingCompany = shippingCompany?.Trim();
            shipment.TrackingNumber = trackingNumber?.Trim();
            shipment.Status = normalizedStatus;
            shipment.ShippingFee = shippingFee;
            shipment.Notes = notes?.Trim();
            shipment.UpdatedDate = now;

            if ((normalizedStatus == "Packed" || normalizedStatus == "Shipped" || normalizedStatus == "InTransit" || normalizedStatus == "Delivered")
                && !shipment.PackedDate.HasValue)
            {
                shipment.PackedDate = now;
            }
            if ((normalizedStatus == "Shipped" || normalizedStatus == "InTransit" || normalizedStatus == "Delivered")
                && !shipment.ShippedDate.HasValue)
            {
                shipment.ShippedDate = now;
            }
            if (normalizedStatus == "Delivered" && !shipment.DeliveredDate.HasValue)
            {
                shipment.DeliveredDate = now;
            }

            using (var tx = _unitOfWork.BeginTransaction())
            {
                if (isNew)
                    _unitOfWork.Shipments.Add(shipment);
                else
                    _unitOfWork.Shipments.Update(shipment);

                // Đồng bộ trạng thái đơn hàng khi vận đơn đóng gói / đang giao / đã giao
                if (normalizedStatus == "Packed" && (order.Status == "Pending" || order.Status == "Paid"))
                {
                    order.Status = "Processing";
                    order.ApprovedDate = order.ApprovedDate ?? now;
                    order.UpdatedDate = now;
                    _unitOfWork.Orders.Update(order);
                }
                else if ((normalizedStatus == "Shipped" || normalizedStatus == "InTransit") &&
                    order.Status != "Shipped" && order.Status != "Delivered" && order.Status != "Cancelled")
                {
                    order.Status = "Shipped";
                    order.ApprovedDate = order.ApprovedDate ?? now;
                    order.ShippedDate = order.ShippedDate ?? now;
                    order.UpdatedDate = now;
                    _unitOfWork.Orders.Update(order);
                }
                else if (normalizedStatus == "Delivered" &&
                         order.Status != "Delivered" && order.Status != "Cancelled")
                {
                    order.Status = "Delivered";
                    order.ApprovedDate = order.ApprovedDate ?? now;
                    order.ShippedDate = order.ShippedDate ?? now;
                    order.CompletedDate = order.CompletedDate ?? now;
                    order.UpdatedDate = now;
                    _unitOfWork.Orders.Update(order);
                }

                _unitOfWork.Complete();
                tx.Commit();
            }

            return shipment;
        }
    }
}
