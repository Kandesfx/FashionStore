using System;
using Unity;
using Unity.AspNet.Mvc;
using Unity.Lifetime;
using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Repositories.Implementations;
using FashionStore.Services.Interfaces;
using FashionStore.Services.Implementations;

namespace FashionStore
{
    /// <summary>
    /// Specifies the Unity configuration for the main container.
    /// </summary>
    public static class UnityConfig
    {
        #region Unity Container
        private static Lazy<IUnityContainer> container =
          new Lazy<IUnityContainer>(() =>
          {
              var container = new UnityContainer();
              RegisterTypes(container);
              return container;
          });

        /// <summary>
        /// Configured Unity Container.
        /// </summary>
        public static IUnityContainer Container => container.Value;
        #endregion

        /// <summary>
        /// Registers the type mappings with the Unity container.
        /// </summary>
        /// <param name="container">The unity container to configure.</param>
        public static void RegisterTypes(IUnityContainer container)
        {
            // Register DbContext & Unit of Work per HTTP request
            container.RegisterType<eFashionStoreEntities>(new PerRequestLifetimeManager());
            container.RegisterType<ApplicationDbContext>(new PerRequestLifetimeManager());

            container.RegisterType<IUnitOfWork, UnitOfWork>(new PerRequestLifetimeManager());

            // Register Repositories
            container.RegisterType<IProductRepository, ProductRepository>();
            container.RegisterType<ICategoryRepository, CategoryRepository>();
            container.RegisterType<IOrderRepository, OrderRepository>();
            container.RegisterType<IOrderDetailRepository, OrderDetailRepository>();
            container.RegisterType<IUserRepository, UserRepository>();
            container.RegisterType<ICartRepository, CartRepository>();
            container.RegisterType<ICartItemRepository, CartItemRepository>();
            container.RegisterType<IRoleRepository, RoleRepository>();
            container.RegisterType<IProductReviewRepository, ProductReviewRepository>();
            container.RegisterType<IReviewCommentRepository, ReviewCommentRepository>();
            container.RegisterType<IReviewImageRepository, ReviewImageRepository>();
            container.RegisterType<IReviewHelpfulRepository, ReviewHelpfulRepository>();
            container.RegisterType<IReviewReportRepository, ReviewReportRepository>();
            container.RegisterType<IInventoryTransactionRepository, InventoryTransactionRepository>();
            container.RegisterType<IPromotionRepository, PromotionRepository>();
            container.RegisterType<ICouponRepository, CouponRepository>();
            container.RegisterType<ICouponUsageRepository, CouponUsageRepository>();
            container.RegisterType<IProductVariantRepository, ProductVariantRepository>();
            container.RegisterType<IPaymentRepository, PaymentRepository>();
            container.RegisterType<IBrandRepository, BrandRepository>();
            container.RegisterType<IMaterialRepository, MaterialRepository>();
            container.RegisterType<ISizeRepository, SizeRepository>();
            container.RegisterType<IColorRepository, ColorRepository>();
            container.RegisterType<IProductImageRepository, ProductImageRepository>();
            container.RegisterType<ISupplierRepository, SupplierRepository>();
            container.RegisterType<IStockReceiptRepository, StockReceiptRepository>();
            container.RegisterType<IPromotionTargetRepository, PromotionTargetRepository>();
            container.RegisterType<IWishlistRepository, WishlistRepository>();
            container.RegisterType<IAddressRepository, AddressRepository>();
            container.RegisterType<ICollectionRepository, CollectionRepository>();
            container.RegisterType<IProductCollectionRepository, ProductCollectionRepository>();
            container.RegisterType<IShipmentRepository, ShipmentRepository>();
            container.RegisterType<IReturnRepository, ReturnRepository>();
            container.RegisterType<IRefundRepository, RefundRepository>();
            container.RegisterType<IAuditLogRepository, AuditLogRepository>();
            container.RegisterType<IPermissionRepository, PermissionRepository>();
            container.RegisterType<IRolePermissionRepository, RolePermissionRepository>();

            // Register Services
            container.RegisterType<IProductService, ProductService>();
            container.RegisterType<ICategoryService, CategoryService>();
            container.RegisterType<IUserService, UserService>();
            container.RegisterType<ICartService, CartService>();
            container.RegisterType<IOrderService, OrderService>();
            container.RegisterType<IEmailService, EmailService>();
            container.RegisterType<ISePayService, SePayService>();
            container.RegisterType<IProductReviewService, ProductReviewService>();
            container.RegisterType<IInventoryService, InventoryService>();
            container.RegisterType<IPromotionService, PromotionService>();
            container.RegisterType<ICouponService, CouponService>();
            container.RegisterType<IProductVariantService, ProductVariantService>();
            container.RegisterType<IBrandService, BrandService>();
            container.RegisterType<IMaterialService, MaterialService>();
            container.RegisterType<IAttributeService, AttributeService>();
            container.RegisterType<ISupplierService, SupplierService>();
            container.RegisterType<IStockReceiptService, StockReceiptService>();
            container.RegisterType<IWishlistService, WishlistService>();
            container.RegisterType<IProductImageService, ProductImageService>();
            container.RegisterType<IAddressService, AddressService>();
            container.RegisterType<ICollectionService, CollectionService>();
            container.RegisterType<IShipmentService, ShipmentService>();
            container.RegisterType<IReturnService, ReturnService>();
            container.RegisterType<IRefundService, RefundService>();
            container.RegisterType<IAuditLogService, AuditLogService>();
            container.RegisterType<IPermissionService, PermissionService>();
            container.RegisterType<IShippingService, ShippingService>();
        }
    }
}