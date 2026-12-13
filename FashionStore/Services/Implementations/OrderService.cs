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

        public void UpdateOrderStatus(int orderId, string status)
        {
            var order = GetById(orderId);
            if (order == null)
                throw new InvalidOperationException("Đơn hàng không tồn tại");

            // Hợp lệ cả các trạng thái thanh toán
            var validStatuses = new[] { "Pending", "Paid", "Failed", "Processing", "Shipped", "Delivered", "Cancelled" };
            if (!validStatuses.Contains(status))
                throw new ArgumentException("Trạng thái không hợp lệ");

            order.Status = status;
            order.UpdatedDate = DateTime.Now;

            switch (status)
            {
                case "Processing":
                    if (!order.ApprovedDate.HasValue) order.ApprovedDate = DateTime.Now;
                    break;
                case "Shipped":
                    if (!order.ShippedDate.HasValue) order.ShippedDate = DateTime.Now;
                    break;
                case "Delivered":
                    if (!order.CompletedDate.HasValue) order.CompletedDate = DateTime.Now;
                    break;
                case "Cancelled":
                    if (!order.CancelledDate.HasValue) order.CancelledDate = DateTime.Now;
                    break;
            }

            _orderRepository.Update(order);
            _unitOfWork.Complete();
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
                // Trả lại tồn kho cho các sản phẩm/biến thể trong đơn hàng
                if (order.OrderDetails != null && order.OrderDetails.Any())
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
                            ReferenceCode = $"ORD-{order.Id}",
                            Notes = $"Hoàn kho hủy đơn hàng #{order.Id}",
                            CreatedByUserId = order.UserId > 0 ? (int?)order.UserId : null,
                            CreatedDate = DateTime.Now
                        });
                    }
                }

                order.Status = "Cancelled";
                order.CancelledDate = DateTime.Now;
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
            return new OrderStatistics
            {
                TotalOrders = ordersQuery.Count(),
                TotalRevenue = ordersQuery.Where(o => o.Status == "Delivered").Select(o => (decimal?)o.TotalAmount).Sum() ?? 0m,
                PendingOrders = ordersQuery.Count(o => o.Status == "Pending"),
                CompletedOrders = ordersQuery.Count(o => o.Status == "Delivered")
            };
        }

        public decimal GetRevenueByDateRange(DateTime startDate, DateTime endDate)
        {
            return _orderRepository.Query(asNoTracking: true)
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status == "Delivered")
                .Select(o => (decimal?)o.TotalAmount)
                .Sum() ?? 0m;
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
                .Select(o => new { o.OrderDate, o.TotalAmount })
                .ToList();

            var result = new List<RevenueChartData>();

            for (int i = months - 1; i >= 0; i--)
            {
                var monthRef = endDate.AddMonths(-i);
                var monthStart = new DateTime(monthRef.Year, monthRef.Month, 1);
                var nextMonthStart = monthStart.AddMonths(1);

                var monthOrders = orders.Where(o => o.OrderDate >= monthStart && o.OrderDate < nextMonthStart).ToList();

                result.Add(new RevenueChartData
                {
                    Month = monthStart.ToString("MM/yyyy"),
                    Revenue = monthOrders.Sum(o => o.TotalAmount),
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

