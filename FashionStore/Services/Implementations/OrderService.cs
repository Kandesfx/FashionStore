using FashionStore.Models.Entities;
using FashionStore.Models.ViewModels;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class OrderService : IOrderService
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IOrderDetailRepository _orderDetailRepository;
        private readonly IProductRepository _productRepository;
        private readonly IUnitOfWork _unitOfWork;

        public OrderService(IOrderRepository orderRepository, IOrderDetailRepository orderDetailRepository,
            IProductRepository productRepository, IUnitOfWork unitOfWork)
        {
            _orderRepository = orderRepository;
            _orderDetailRepository = orderDetailRepository;
            _productRepository = productRepository;
            _unitOfWork = unitOfWork;
        }

        public Order GetById(int id)
        {
            return _orderRepository.GetById(id);
        }

        public IEnumerable<Order> GetAll()
        {
            return OrdersWithBuyer().ToList();
        }

        private IQueryable<Order> OrdersWithBuyer()
        {
            return _orderRepository.Query(asNoTracking: true).Include(o => o.User);
        }

        public IEnumerable<Order> GetOrdersByUser(int userId)
        {
            return _orderRepository.Find(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate);
        }

        public void CreateOrder(Order order, List<OrderDetail> orderDetails)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            if (orderDetails == null || !orderDetails.Any())
                throw new ArgumentException("Đơn hàng phải có ít nhất một sản phẩm");

            // Validate order (bao gồm kiểm tra theo ProductVariant nếu có)
            ValidateOrder(orderDetails);

            var subtotal = CalculateOrderTotal(orderDetails);
            if (order.ShippingFee < 0)
            {
                order.ShippingFee = 0;
            }
            var expectedTotal = subtotal - order.DiscountAmount + order.ShippingFee;
            if (expectedTotal < 0) expectedTotal = 0;
            order.TotalAmount = expectedTotal;
            order.OrderDate = DateTime.Now;
            order.Status = "Pending";

            using (var tx = _unitOfWork.BeginTransaction())
            {
                _orderRepository.Add(order);
                _unitOfWork.Complete();

                foreach (var detail in orderDetails)
                {
                    var product = _productRepository.GetById(detail.ProductId);
                    if (product == null)
                        throw new InvalidOperationException($"Không tìm thấy sản phẩm #{detail.ProductId}");

                    detail.OrderId = order.Id;
                    detail.CostPrice = product.CostPrice;
                    _orderDetailRepository.Add(detail);

                    if (detail.ProductVariantId.HasValue)
                    {
                        var variant = _unitOfWork.ProductVariants.GetById(detail.ProductVariantId.Value);
                        if (variant == null || !variant.IsActive)
                            throw new InvalidOperationException($"Biến thể của sản phẩm '{product.ProductName}' không tồn tại.");
                        if (variant.Stock < detail.Quantity)
                            throw new InvalidOperationException($"Biến thể của sản phẩm '{product.ProductName}' chỉ còn {variant.Stock} sản phẩm.");

                        variant.Stock -= detail.Quantity;
                        _unitOfWork.ProductVariants.Update(variant);

                        product.Stock = Math.Max(0, product.Stock - detail.Quantity);
                        _productRepository.Update(product);
                    }
                    else
                    {
                        if (product.Stock < detail.Quantity)
                            throw new InvalidOperationException($"Sản phẩm {product.ProductName} không đủ tồn kho");

                        product.Stock -= detail.Quantity;
                        _productRepository.Update(product);
                    }

                    _unitOfWork.InventoryTransactions.Add(new InventoryTransaction
                    {
                        ProductId = detail.ProductId,
                        ProductVariantId = detail.ProductVariantId,
                        OrderId = order.Id,
                        UnitCost = product.CostPrice,
                        TransactionType = "Sale",
                        Quantity = detail.Quantity,
                        ReferenceCode = $"ORD-{order.Id}",
                        Notes = $"Bán hàng - Đơn hàng #{order.Id}",
                        CreatedByUserId = order.UserId > 0 ? (int?)order.UserId : null,
                        CreatedDate = DateTime.Now
                    });
                }

                _unitOfWork.Complete();
                tx.Commit();
            }
        }

        private static bool IsAllowedOrderStatusTransition(string currentStatus, string nextStatus)
        {
            if (string.Equals(currentStatus, nextStatus, StringComparison.OrdinalIgnoreCase))
                return true;

            switch (currentStatus)
            {
                case "Pending":
                case "Paid":
                case "Failed":
                    return nextStatus == "Paid" || nextStatus == "Failed" || nextStatus == "Processing" || nextStatus == "Shipped" || nextStatus == "Cancelled";
                case "Processing":
                    return nextStatus == "Shipped" || nextStatus == "Cancelled";
                case "Shipped":
                    return nextStatus == "Cancelled";
                case "Delivered":
                case "Cancelled":
                    return false;
                default:
                    return false;
            }
        }

        private void RestockAndRollbackForCancellation(Order order, int? actorUserId)
        {
            var refCode = $"ORD-{order.Id}";
            var alreadyRestocked = _unitOfWork.InventoryTransactions.Exists(
                it => it.ReferenceCode == refCode && it.TransactionType == "Return");

            if (!alreadyRestocked && order.OrderDetails != null && order.OrderDetails.Any())
            {
                foreach (var detail in order.OrderDetails)
                {
                    if (detail.ProductVariantId.HasValue)
                    {
                        var variant = _unitOfWork.ProductVariants.GetById(detail.ProductVariantId.Value);
                        if (variant != null)
                        {
                            variant.Stock += detail.Quantity;
                            _unitOfWork.ProductVariants.Update(variant);
                        }
                    }

                    var product = _productRepository.GetById(detail.ProductId);
                    if (product != null)
                    {
                        product.Stock += detail.Quantity;
                        _productRepository.Update(product);
                    }

                    _unitOfWork.InventoryTransactions.Add(new InventoryTransaction
                    {
                        ProductId = detail.ProductId,
                        ProductVariantId = detail.ProductVariantId,
                        OrderId = order.Id,
                        UnitCost = detail.CostPrice ?? product?.CostPrice,
                        TransactionType = "Return",
                        Quantity = detail.Quantity,
                        ReferenceCode = refCode,
                        Notes = $"Hoàn kho hủy đơn hàng #{order.Id}",
                        CreatedByUserId = actorUserId,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            // Hoàn lượt sử dụng coupon (nếu đơn có dùng mã giảm giá)
            var usages = _unitOfWork.CouponUsages.Find(cu => cu.OrderId == order.Id).ToList();
            if (usages.Any())
            {
                foreach (var usage in usages)
                {
                    var coupon = _unitOfWork.Coupons.GetById(usage.CouponId);
                    if (coupon != null && coupon.UsedCount > 0)
                    {
                        coupon.UsedCount = Math.Max(0, coupon.UsedCount - 1);
                        _unitOfWork.Coupons.Update(coupon);
                    }
                }
                _unitOfWork.CouponUsages.RemoveRange(usages);
            }

            // Đồng bộ vận đơn chưa giao về trạng thái Failed khi hủy đơn
            var shipments = _unitOfWork.Shipments.GetByOrderId(order.Id).ToList();
            foreach (var shp in shipments)
            {
                if (!string.Equals(shp.Status, "Delivered", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(shp.Status, "Failed", StringComparison.OrdinalIgnoreCase))
                {
                    shp.Status = "Failed";
                    shp.Notes = string.IsNullOrWhiteSpace(shp.Notes)
                        ? "Đơn hàng đã bị hủy"
                        : shp.Notes + " | Đơn hàng đã bị hủy";
                    shp.UpdatedDate = DateTime.Now;
                    _unitOfWork.Shipments.Update(shp);
                }
            }
        }

        public void UpdateOrderStatus(int orderId, string status)
        {
            var order = GetById(orderId);
            if (order == null)
                throw new InvalidOperationException("Đơn hàng không tồn tại");

            if (string.Equals(status, "Delivered", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Trạng thái 'Đã nhận hàng' chỉ do khách hàng xác nhận sau khi nhận được hàng.");

            var validStatuses = new[] { "Pending", "Paid", "Failed", "Processing", "Shipped", "Delivered", "Cancelled" };
            if (!validStatuses.Contains(status))
                throw new ArgumentException("Trạng thái không hợp lệ");

            if (string.Equals(order.Status, status, StringComparison.OrdinalIgnoreCase))
                return;

            if (!IsAllowedOrderStatusTransition(order.Status, status))
                throw new InvalidOperationException($"Không thể chuyển trạng thái đơn hàng từ '{order.Status}' sang '{status}'.");

            using (var tx = _unitOfWork.BeginTransaction())
            {
                if (status == "Cancelled")
                {
                    RestockAndRollbackForCancellation(order, order.UserId > 0 ? (int?)order.UserId : null);
                }

                order.Status = status;
                order.UpdatedDate = DateTime.Now;

                switch (status)
                {
                    case "Processing":
                        if (!order.ApprovedDate.HasValue) order.ApprovedDate = DateTime.Now;
                        break;
                    case "Shipped":
                        if (!order.ApprovedDate.HasValue) order.ApprovedDate = DateTime.Now;
                        if (!order.ShippedDate.HasValue) order.ShippedDate = DateTime.Now;
                        break;
                    case "Cancelled":
                        if (!order.CancelledDate.HasValue) order.CancelledDate = DateTime.Now;
                        break;
                }

                _orderRepository.Update(order);
                _unitOfWork.Complete();
                tx.Commit();
            }
        }

        public void ConfirmOrderReceived(int orderId, int userId)
        {
            var order = GetById(orderId);
            if (order == null || order.UserId != userId)
                throw new InvalidOperationException("Không tìm thấy đơn hàng hoặc bạn không có quyền xác nhận đơn hàng này.");

            if (string.Equals(order.Status, "Delivered", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Đơn hàng này đã được xác nhận nhận hàng trước đó.");

            if (!string.Equals(order.Status, "Shipped", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ có thể xác nhận đã nhận hàng khi đơn hàng đã được giao đi.");

            var now = DateTime.Now;
            using (var tx = _unitOfWork.BeginTransaction())
            {
                order.Status = "Delivered";
                if (!order.ApprovedDate.HasValue) order.ApprovedDate = now;
                if (!order.ShippedDate.HasValue) order.ShippedDate = now;
                if (!order.CompletedDate.HasValue) order.CompletedDate = now;
                order.UpdatedDate = now;

                var shipments = _unitOfWork.Shipments.GetByOrderId(order.Id).ToList();
                foreach (var shp in shipments)
                {
                    if (!string.Equals(shp.Status, "Failed", StringComparison.OrdinalIgnoreCase))
                    {
                        shp.Status = "Delivered";
                        if (!shp.DeliveredDate.HasValue) shp.DeliveredDate = now;
                        shp.UpdatedDate = now;
                        _unitOfWork.Shipments.Update(shp);
                    }
                }

                _orderRepository.Update(order);
                _unitOfWork.Complete();
                tx.Commit();
            }
        }

        public void UpdateShippingAddress(int orderId, string shippingAddress)
        {
            var order = GetById(orderId);
            if (order == null)
                throw new InvalidOperationException("Đơn hàng không tồn tại");

            if (order.Status != "Pending")
                throw new InvalidOperationException("Chỉ có thể sửa địa chỉ khi đơn hàng đang ở trạng thái Pending");

            if (string.IsNullOrWhiteSpace(shippingAddress))
                throw new ArgumentException("Địa chỉ giao hàng không được để trống");

            order.ShippingAddress = shippingAddress;
            _orderRepository.Update(order);
            _unitOfWork.Complete();
        }

        public void CancelOrder(int orderId)
        {
            var order = GetById(orderId);
            if (order == null)
                throw new InvalidOperationException("Đơn hàng không tồn tại");

            if (order.Status == "Cancelled")
                throw new InvalidOperationException("Đơn hàng đã được hủy trước đó");

            if (order.Status != "Pending" && order.Status != "Paid")
                throw new InvalidOperationException("Chỉ có thể hủy đơn hàng khi đang ở trạng thái Pending hoặc Paid");

            using (var tx = _unitOfWork.BeginTransaction())
            {
                RestockAndRollbackForCancellation(order, order.UserId > 0 ? (int?)order.UserId : null);

                order.Status = "Cancelled";
                order.CancelledDate = DateTime.Now;
                order.UpdatedDate = DateTime.Now;
                _orderRepository.Update(order);
                _unitOfWork.Complete();
                tx.Commit();
            }
        }

        public decimal CalculateOrderTotal(List<OrderDetail> orderDetails)
        {
            // This method is kept for backward compatibility
            // TotalAmount should already include ShippingFee when passed from OrderController
            return orderDetails.Sum(od => od.SubTotal);
        }

        public bool ValidateOrder(List<OrderDetail> orderDetails)
        {
            if (orderDetails == null || !orderDetails.Any())
            {
                throw new InvalidOperationException("Giỏ hàng trống. Vui lòng thêm sản phẩm vào giỏ hàng trước khi đặt hàng.");
            }

            var qtyByProduct = new Dictionary<int, int>();
            var qtyByVariant = new Dictionary<int, int>();

            foreach (var detail in orderDetails)
            {
                if (detail == null)
                {
                    throw new InvalidOperationException("Thông tin sản phẩm không hợp lệ.");
                }

                if (detail.ProductId <= 0)
                {
                    throw new InvalidOperationException($"Mã sản phẩm không hợp lệ: {detail.ProductId}");
                }

                var product = _productRepository.GetById(detail.ProductId);
                if (product == null)
                {
                    throw new InvalidOperationException($"Không tìm thấy sản phẩm với mã: {detail.ProductId}");
                }

                if (!product.IsActive)
                {
                    throw new InvalidOperationException($"Sản phẩm '{product.ProductName}' đã ngừng bán.");
                }

                if (detail.Quantity <= 0)
                {
                    throw new InvalidOperationException($"Số lượng sản phẩm '{product.ProductName}' phải lớn hơn 0.");
                }

                if (detail.ProductVariantId.HasValue)
                {
                    var variant = _unitOfWork.ProductVariants.GetById(detail.ProductVariantId.Value);
                    if (variant == null || !variant.IsActive || variant.ProductId != detail.ProductId)
                    {
                        throw new InvalidOperationException($"Biến thể của sản phẩm '{product.ProductName}' không tồn tại hoặc đã ngừng bán.");
                    }

                    var currentVariantQty = qtyByVariant.ContainsKey(variant.Id) ? qtyByVariant[variant.Id] : 0;
                    var totalVariantQty = currentVariantQty + detail.Quantity;
                    if (variant.Stock < totalVariantQty)
                    {
                        throw new InvalidOperationException($"Sản phẩm '{product.ProductName}' ({variant.Size}/{variant.Color}) chỉ còn {variant.Stock} sản phẩm trong kho.");
                    }
                    qtyByVariant[variant.Id] = totalVariantQty;
                }
                else
                {
                    var currentProductQty = qtyByProduct.ContainsKey(product.Id) ? qtyByProduct[product.Id] : 0;
                    var totalProductQty = currentProductQty + detail.Quantity;
                    if (product.Stock < totalProductQty)
                    {
                        throw new InvalidOperationException($"Sản phẩm '{product.ProductName}' chỉ còn {product.Stock} sản phẩm trong kho. Vui lòng giảm số lượng.");
                    }
                    qtyByProduct[product.Id] = totalProductQty;
                }
            }
            return true;
        }

        public IEnumerable<Order> GetOrdersByStatus(string status)
        {
            return OrdersWithBuyer().Where(o => o.Status == status)
                .OrderByDescending(o => o.OrderDate).ToList();
        }

        public OrderStatistics GetOrderStatistics()
        {
            var ordersQuery = _orderRepository.Query(asNoTracking: true);
            var grossRevenue = ordersQuery.Where(o => o.Status == "Delivered").Select(o => (decimal?)o.TotalAmount).Sum() ?? 0m;
            var refundedAmount = (from r in _unitOfWork.Refunds.Query(asNoTracking: true)
                                  join o in ordersQuery on r.OrderId equals o.Id
                                  where o.Status == "Delivered" && r.Status == "Completed"
                                  select (decimal?)r.Amount).Sum() ?? 0m;

            return new OrderStatistics
            {
                TotalOrders = ordersQuery.Count(),
                TotalRevenue = Math.Max(0m, grossRevenue - refundedAmount),
                PendingOrders = ordersQuery.Count(o => o.Status == "Pending"),
                CompletedOrders = ordersQuery.Count(o => o.Status == "Delivered")
            };
        }

        public decimal GetRevenueByDateRange(DateTime startDate, DateTime endDate)
        {
            var deliveredOrders = _orderRepository.Query(asNoTracking: true)
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status == "Delivered");

            var grossRevenue = deliveredOrders.Select(o => (decimal?)o.TotalAmount).Sum() ?? 0m;
            var refundedAmount = (from r in _unitOfWork.Refunds.Query(asNoTracking: true)
                                  join o in deliveredOrders on r.OrderId equals o.Id
                                  where r.Status == "Completed"
                                  select (decimal?)r.Amount).Sum() ?? 0m;

            return Math.Max(0m, grossRevenue - refundedAmount);
        }

        public int GetOrderCountByDateRange(DateTime startDate, DateTime endDate)
        {
            return _orderRepository.Query(asNoTracking: true)
                .Count(o => o.OrderDate >= startDate && o.OrderDate <= endDate);
        }

        public IEnumerable<TopProductViewModel> GetTopSellingProducts(int topCount = 10, DateTime? startDate = null, DateTime? endDate = null)
        {
            var ordersQuery = _orderRepository.Query(asNoTracking: true)
                .Where(o => o.Status == "Delivered");

            if (startDate.HasValue && endDate.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.OrderDate >= startDate.Value && o.OrderDate <= endDate.Value);
            }

            var query = from od in _orderDetailRepository.Query(asNoTracking: true)
                        join o in ordersQuery on od.OrderId equals o.Id
                        join p in _productRepository.Query(asNoTracking: true) on od.ProductId equals p.Id
                        group od by new { od.ProductId, p.ProductName, p.ImageUrl } into g
                        select new TopProductViewModel
                        {
                            ProductId = g.Key.ProductId,
                            ProductName = g.Key.ProductName,
                            ImageUrl = g.Key.ImageUrl ?? "",
                            QuantitySold = g.Sum(x => x.Quantity),
                            Revenue = g.Sum(x => x.SubTotal)
                        };

            return query
                .OrderByDescending(p => p.QuantitySold)
                .Take(topCount)
                .ToList();
        }

        public List<RevenueChartData> GetRevenueByMonth(int months = 6)
        {
            var endDate = DateTime.Now;
            var firstMonthRef = endDate.AddMonths(-(months - 1));
            var startDate = new DateTime(firstMonthRef.Year, firstMonthRef.Month, 1);

            var orders = _orderRepository.Query(asNoTracking: true)
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status == "Delivered")
                .Select(o => new { o.Id, o.OrderDate, o.TotalAmount })
                .ToList();

            var orderIds = orders.Select(o => o.Id).ToList();
            var completedRefundsByOrder = _unitOfWork.Refunds.Query(asNoTracking: true)
                .Where(r => orderIds.Contains(r.OrderId) && r.Status == "Completed")
                .GroupBy(r => r.OrderId)
                .Select(g => new { OrderId = g.Key, Amount = g.Sum(x => x.Amount) })
                .ToDictionary(x => x.OrderId, x => x.Amount);

            var result = new List<RevenueChartData>();

            for (int i = months - 1; i >= 0; i--)
            {
                var monthRef = endDate.AddMonths(-i);
                var monthStart = new DateTime(monthRef.Year, monthRef.Month, 1);
                var nextMonthStart = monthStart.AddMonths(1);

                var monthOrders = orders.Where(o => o.OrderDate >= monthStart && o.OrderDate < nextMonthStart).ToList();
                var gross = monthOrders.Sum(o => o.TotalAmount);
                var refunded = monthOrders.Sum(o => completedRefundsByOrder.ContainsKey(o.Id) ? completedRefundsByOrder[o.Id] : 0m);

                result.Add(new RevenueChartData
                {
                    Month = monthStart.ToString("MM/yyyy"),
                    Revenue = Math.Max(0m, gross - refunded),
                    OrderCount = monthOrders.Count
                });
            }

            return result;
        }

        public List<OrderChartData> GetOrdersByStatusChart()
        {
            var countsByStatus = _orderRepository.Query(asNoTracking: true)
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList()
                .ToDictionary(x => x.Status ?? string.Empty, x => x.Count, StringComparer.OrdinalIgnoreCase);

            var statuses = new[] { "Pending", "Paid", "Processing", "Shipped", "Delivered", "Cancelled" };

            return statuses.Select(status => new OrderChartData
            {
                Status = status,
                Count = countsByStatus.ContainsKey(status) ? countsByStatus[status] : 0
            }).ToList();
        }
    }
}

