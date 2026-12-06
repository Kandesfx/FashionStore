using System;
using System.Data.Entity;

namespace FashionStore.Repositories.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IProductRepository Products { get; }
        ICategoryRepository Categories { get; }
        IOrderRepository Orders { get; }
        IOrderDetailRepository OrderDetails { get; }
        IUserRepository Users { get; }
        ICartRepository Carts { get; }
        ICartItemRepository CartItems { get; }
        IRoleRepository Roles { get; }
        IProductReviewRepository ProductReviews { get; }
        IReviewCommentRepository ReviewComments { get; }
        IReviewImageRepository ReviewImages { get; }
        IReviewHelpfulRepository ReviewHelpfuls { get; }
        IReviewReportRepository ReviewReports { get; }
        IInventoryTransactionRepository InventoryTransactions { get; }
        IPromotionRepository Promotions { get; }
        ICouponRepository Coupons { get; }
        ICouponUsageRepository CouponUsages { get; }
        IProductVariantRepository ProductVariants { get; }
        IPaymentRepository Payments { get; }
        IBrandRepository Brands { get; }
        IMaterialRepository Materials { get; }
        ISizeRepository Sizes { get; }
        IColorRepository Colors { get; }
        IProductImageRepository ProductImages { get; }
        ISupplierRepository Suppliers { get; }
        IStockReceiptRepository StockReceipts { get; }
        IPromotionTargetRepository PromotionTargets { get; }
        IWishlistRepository Wishlists { get; }
        IAddressRepository Addresses { get; }
        ICollectionRepository Collections { get; }
        IProductCollectionRepository ProductCollections { get; }
        IShipmentRepository Shipments { get; }
        IReturnRepository Returns { get; }
        IRefundRepository Refunds { get; }
        IAuditLogRepository AuditLogs { get; }
        IPermissionRepository Permissions { get; }
        IRolePermissionRepository RolePermissions { get; }

        int Complete();
        DbContextTransaction BeginTransaction();
    }
}

