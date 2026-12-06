using FashionStore.Data;
using FashionStore.Repositories.Implementations;
using FashionStore.Repositories.Interfaces;
using System;
using System.Data.Entity;

namespace FashionStore.Repositories.Implementations
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        
        private IProductRepository _products;
        private ICategoryRepository _categories;
        private IOrderRepository _orders;
        private IOrderDetailRepository _orderDetails;
        private IUserRepository _users;
        private ICartRepository _carts;
        private ICartItemRepository _cartItems;
        private IRoleRepository _roles;
        private IProductReviewRepository _productReviews;
        private IReviewCommentRepository _reviewComments;
        private IReviewImageRepository _reviewImages;
        private IReviewHelpfulRepository _reviewHelpfuls;
        private IReviewReportRepository _reviewReports;
        private IInventoryTransactionRepository _inventoryTransactions;
        private IPromotionRepository _promotions;
        private ICouponRepository _coupons;
        private ICouponUsageRepository _couponUsages;
        private IProductVariantRepository _productVariants;
        private IPaymentRepository _payments;
        private IBrandRepository _brands;
        private IMaterialRepository _materials;
        private ISizeRepository _sizes;
        private IColorRepository _colors;
        private IProductImageRepository _productImages;
        private ISupplierRepository _suppliers;
        private IStockReceiptRepository _stockReceipts;
        private IPromotionTargetRepository _promotionTargets;
        private IWishlistRepository _wishlists;
        private IAddressRepository _addresses;
        private ICollectionRepository _collections;
        private IProductCollectionRepository _productCollections;
        private IShipmentRepository _shipments;
        private IReturnRepository _returns;
        private IRefundRepository _refunds;
        private IAuditLogRepository _auditLogs;
        private IPermissionRepository _permissions;
        private IRolePermissionRepository _rolePermissions;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public IProductRepository Products
        {
            get
            {
                return _products ?? (_products = new ProductRepository(_context));
            }
        }

        public ICategoryRepository Categories
        {
            get
            {
                return _categories ?? (_categories = new CategoryRepository(_context));
            }
        }

        public IOrderRepository Orders
        {
            get
            {
                return _orders ?? (_orders = new OrderRepository(_context));
            }
        }

        public IOrderDetailRepository OrderDetails
        {
            get
            {
                return _orderDetails ?? (_orderDetails = new OrderDetailRepository(_context));
            }
        }

        public IUserRepository Users
        {
            get
            {
                return _users ?? (_users = new UserRepository(_context));
            }
        }

        public ICartRepository Carts
        {
            get
            {
                return _carts ?? (_carts = new CartRepository(_context));
            }
        }

        public ICartItemRepository CartItems
        {
            get
            {
                return _cartItems ?? (_cartItems = new CartItemRepository(_context));
            }
        }

        public IRoleRepository Roles
        {
            get
            {
                return _roles ?? (_roles = new RoleRepository(_context));
            }
        }

        public IProductReviewRepository ProductReviews
        {
            get
            {
                return _productReviews ?? (_productReviews = new ProductReviewRepository(_context));
            }
        }

        public IReviewCommentRepository ReviewComments
        {
            get
            {
                return _reviewComments ?? (_reviewComments = new ReviewCommentRepository(_context));
            }
        }

        public IReviewImageRepository ReviewImages
        {
            get
            {
                return _reviewImages ?? (_reviewImages = new ReviewImageRepository(_context));
            }
        }

        public IReviewHelpfulRepository ReviewHelpfuls
        {
            get
            {
                return _reviewHelpfuls ?? (_reviewHelpfuls = new ReviewHelpfulRepository(_context));
            }
        }

        public IReviewReportRepository ReviewReports
        {
            get
            {
                return _reviewReports ?? (_reviewReports = new ReviewReportRepository(_context));
            }
        }

        public IInventoryTransactionRepository InventoryTransactions
        {
            get
            {
                return _inventoryTransactions ?? (_inventoryTransactions = new InventoryTransactionRepository(_context));
            }
        }

        public IPromotionRepository Promotions
        {
            get
            {
                return _promotions ?? (_promotions = new PromotionRepository(_context));
            }
        }

        public ICouponRepository Coupons
        {
            get
            {
                return _coupons ?? (_coupons = new CouponRepository(_context));
            }
        }

        public ICouponUsageRepository CouponUsages
        {
            get
            {
                return _couponUsages ?? (_couponUsages = new CouponUsageRepository(_context));
            }
        }

        public IProductVariantRepository ProductVariants
        {
            get
            {
                return _productVariants ?? (_productVariants = new ProductVariantRepository(_context));
            }
        }

        public IPaymentRepository Payments
        {
            get
            {
                return _payments ?? (_payments = new PaymentRepository(_context));
            }
        }

        public IBrandRepository Brands
        {
            get { return _brands ?? (_brands = new BrandRepository(_context)); }
        }

        public IMaterialRepository Materials
        {
            get { return _materials ?? (_materials = new MaterialRepository(_context)); }
        }

        public ISizeRepository Sizes
        {
            get { return _sizes ?? (_sizes = new SizeRepository(_context)); }
        }

        public IColorRepository Colors
        {
            get { return _colors ?? (_colors = new ColorRepository(_context)); }
        }

        public IProductImageRepository ProductImages
        {
            get { return _productImages ?? (_productImages = new ProductImageRepository(_context)); }
        }

        public ISupplierRepository Suppliers
        {
            get { return _suppliers ?? (_suppliers = new SupplierRepository(_context)); }
        }

        public IStockReceiptRepository StockReceipts
        {
            get { return _stockReceipts ?? (_stockReceipts = new StockReceiptRepository(_context)); }
        }

        public IPromotionTargetRepository PromotionTargets
        {
            get { return _promotionTargets ?? (_promotionTargets = new PromotionTargetRepository(_context)); }
        }

        public IWishlistRepository Wishlists
        {
            get { return _wishlists ?? (_wishlists = new WishlistRepository(_context)); }
        }

        public IAddressRepository Addresses
        {
            get { return _addresses ?? (_addresses = new AddressRepository(_context)); }
        }

        public ICollectionRepository Collections
        {
            get { return _collections ?? (_collections = new CollectionRepository(_context)); }
        }

        public IProductCollectionRepository ProductCollections
        {
            get { return _productCollections ?? (_productCollections = new ProductCollectionRepository(_context)); }
        }

        public IShipmentRepository Shipments
        {
            get { return _shipments ?? (_shipments = new ShipmentRepository(_context)); }
        }

        public IReturnRepository Returns
        {
            get { return _returns ?? (_returns = new ReturnRepository(_context)); }
        }

        public IRefundRepository Refunds
        {
            get { return _refunds ?? (_refunds = new RefundRepository(_context)); }
        }

        public IAuditLogRepository AuditLogs
        {
            get { return _auditLogs ?? (_auditLogs = new AuditLogRepository(_context)); }
        }

        public IPermissionRepository Permissions
        {
            get { return _permissions ?? (_permissions = new PermissionRepository(_context)); }
        }

        public IRolePermissionRepository RolePermissions
        {
            get { return _rolePermissions ?? (_rolePermissions = new RolePermissionRepository(_context)); }
        }

        public int Complete()
        {
            return _context.SaveChanges();
        }

        public DbContextTransaction BeginTransaction()
        {
            return _context.Database.BeginTransaction();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}

