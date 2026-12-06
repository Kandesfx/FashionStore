-- ============================================================================
-- Full Database Schema for FashionStore (eFashionStore) - 38 Tables
-- Generated to match Entity Framework 6 ApplicationDbContext & Migrations 002-004
-- ============================================================================

IF DB_ID(N'eFashionStore') IS NULL
BEGIN
    CREATE DATABASE [eFashionStore];
END
GO

USE [eFashionStore];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Role
IF OBJECT_ID(N'[dbo].[Role]', N'U') IS NULL
CREATE TABLE [dbo].[Role] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [RoleName] NVARCHAR(50) NOT NULL,
    [Description] NVARCHAR(255) NULL
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Roles_RoleName' AND object_id = OBJECT_ID(N'[dbo].[Role]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Roles_RoleName] ON [dbo].[Role] ([RoleName]);
GO

-- 2. Permission
IF OBJECT_ID(N'[dbo].[Permission]', N'U') IS NULL
CREATE TABLE [dbo].[Permission] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(200) NULL,
    [Module] NVARCHAR(100) NOT NULL,
    [Action] NVARCHAR(50) NOT NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Permission_CreatedDate] DEFAULT (GETDATE())
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Permissions_Name' AND object_id = OBJECT_ID(N'[dbo].[Permission]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Permissions_Name] ON [dbo].[Permission] ([Name]);
GO

-- 3. RolePermission
IF OBJECT_ID(N'[dbo].[RolePermission]', N'U') IS NULL
CREATE TABLE [dbo].[RolePermission] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [RoleId] INT NOT NULL,
    [PermissionId] INT NOT NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_RolePermission_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_RolePermission_Role] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Role]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_RolePermission_Permission] FOREIGN KEY ([PermissionId]) REFERENCES [dbo].[Permission]([Id]) ON DELETE CASCADE
);
GO

-- 4. User
IF OBJECT_ID(N'[dbo].[User]', N'U') IS NULL
CREATE TABLE [dbo].[User] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Username] NVARCHAR(50) NOT NULL,
    [Email] NVARCHAR(100) NOT NULL,
    [PasswordHash] NVARCHAR(255) NOT NULL,
    [FullName] NVARCHAR(100) NULL,
    [Phone] NVARCHAR(20) NULL,
    [Address] NVARCHAR(255) NULL,
    [RoleId] INT NOT NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_User_CreatedDate] DEFAULT (GETDATE()),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_User_IsActive] DEFAULT (1),
    [Gender] NVARCHAR(50) NULL,
    [DateOfBirth] DATETIME NULL,
    [ConversionChannel] NVARCHAR(100) NULL,
    [TotalOrderValue] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_User_TotalOrderValue] DEFAULT (0),
    [TotalOrders] INT NOT NULL CONSTRAINT [DF_User_TotalOrders] DEFAULT (0),
    [InternalNotes] NVARCHAR(500) NULL,
    [UpdatedDate] DATETIME NULL,
    [LastLoginDate] DATETIME NULL,
    CONSTRAINT [FK_User_Role] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Role]([Id])
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_Username' AND object_id = OBJECT_ID(N'[dbo].[User]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Users_Username] ON [dbo].[User] ([Username]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_Email' AND object_id = OBJECT_ID(N'[dbo].[User]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Users_Email] ON [dbo].[User] ([Email]);
GO

-- 5. Address
IF OBJECT_ID(N'[dbo].[Address]', N'U') IS NULL
CREATE TABLE [dbo].[Address] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [UserId] INT NOT NULL,
    [RecipientName] NVARCHAR(100) NOT NULL,
    [Phone] NVARCHAR(20) NOT NULL,
    [StreetAddress] NVARCHAR(200) NOT NULL,
    [Ward] NVARCHAR(100) NULL,
    [District] NVARCHAR(100) NULL,
    [Province] NVARCHAR(100) NULL,
    [PostalCode] NVARCHAR(20) NULL,
    [IsDefault] BIT NOT NULL CONSTRAINT [DF_Address_IsDefault] DEFAULT (0),
    [AddressType] NVARCHAR(50) NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Address_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_Address_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id]) ON DELETE CASCADE
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Addresses_UserId' AND object_id = OBJECT_ID(N'[dbo].[Address]'))
    CREATE NONCLUSTERED INDEX [IX_Addresses_UserId] ON [dbo].[Address] ([UserId]);
GO

-- 6. AuditLog
IF OBJECT_ID(N'[dbo].[AuditLog]', N'U') IS NULL
CREATE TABLE [dbo].[AuditLog] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [TableName] NVARCHAR(100) NOT NULL,
    [RecordId] INT NOT NULL,
    [Action] NVARCHAR(50) NOT NULL,
    [FieldName] NVARCHAR(100) NULL,
    [OldValue] NTEXT NULL,
    [NewValue] NTEXT NULL,
    [UserId] INT NULL,
    [IpAddress] NVARCHAR(50) NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_AuditLog_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_AuditLog_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id])
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLogs_TableName' AND object_id = OBJECT_ID(N'[dbo].[AuditLog]'))
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_TableName] ON [dbo].[AuditLog] ([TableName]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLogs_TableName_RecordId' AND object_id = OBJECT_ID(N'[dbo].[AuditLog]'))
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_TableName_RecordId] ON [dbo].[AuditLog] ([TableName], [RecordId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLogs_CreatedDate' AND object_id = OBJECT_ID(N'[dbo].[AuditLog]'))
    CREATE NONCLUSTERED INDEX [IX_AuditLogs_CreatedDate] ON [dbo].[AuditLog] ([CreatedDate]);
GO

-- 7. Category
IF OBJECT_ID(N'[dbo].[Category]', N'U') IS NULL
CREATE TABLE [dbo].[Category] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [CategoryName] NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [ImageUrl] NVARCHAR(255) NULL,
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_Category_DisplayOrder] DEFAULT (0),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Category_IsActive] DEFAULT (1),
    [ParentCategoryId] INT NULL,
    [Slug] NVARCHAR(200) NULL,
    [MetaTitle] NVARCHAR(200) NULL,
    [MetaDescription] NVARCHAR(500) NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Category_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_Category_ParentCategory] FOREIGN KEY ([ParentCategoryId]) REFERENCES [dbo].[Category]([Id])
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Categories_CategoryName' AND object_id = OBJECT_ID(N'[dbo].[Category]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Categories_CategoryName] ON [dbo].[Category] ([CategoryName]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Categories_Slug' AND object_id = OBJECT_ID(N'[dbo].[Category]'))
    CREATE NONCLUSTERED INDEX [IX_Categories_Slug] ON [dbo].[Category] ([Slug]);
GO

-- 8. Brand
IF OBJECT_ID(N'[dbo].[Brand]', N'U') IS NULL
CREATE TABLE [dbo].[Brand] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [BrandName] NVARCHAR(100) NOT NULL,
    [Slug] NVARCHAR(150) NULL,
    [LogoUrl] NVARCHAR(255) NULL,
    [OriginCountry] NVARCHAR(100) NULL,
    [Description] NVARCHAR(500) NULL,
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_Brand_DisplayOrder] DEFAULT (0),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Brand_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Brand_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Brands_BrandName' AND object_id = OBJECT_ID(N'[dbo].[Brand]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Brands_BrandName] ON [dbo].[Brand] ([BrandName]);
GO

-- 9. Material
IF OBJECT_ID(N'[dbo].[Material]', N'U') IS NULL
CREATE TABLE [dbo].[Material] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [MaterialName] NVARCHAR(100) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Material_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Material_CreatedDate] DEFAULT (GETDATE())
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Materials_MaterialName' AND object_id = OBJECT_ID(N'[dbo].[Material]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Materials_MaterialName] ON [dbo].[Material] ([MaterialName]);
GO

-- 10. Size
IF OBJECT_ID(N'[dbo].[Size]', N'U') IS NULL
CREATE TABLE [dbo].[Size] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [SizeCode] NVARCHAR(30) NOT NULL,
    [SizeName] NVARCHAR(50) NULL,
    [SizeGroup] NVARCHAR(30) NOT NULL CONSTRAINT [DF_Size_SizeGroup] DEFAULT (N'Top'),
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_Size_DisplayOrder] DEFAULT (0),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Size_IsActive] DEFAULT (1)
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Sizes_SizeCode_SizeGroup' AND object_id = OBJECT_ID(N'[dbo].[Size]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Sizes_SizeCode_SizeGroup] ON [dbo].[Size] ([SizeCode], [SizeGroup]);
GO

-- 11. Color
IF OBJECT_ID(N'[dbo].[Color]', N'U') IS NULL
CREATE TABLE [dbo].[Color] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ColorName] NVARCHAR(50) NOT NULL,
    [HexCode] NVARCHAR(20) NULL,
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_Color_DisplayOrder] DEFAULT (0),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Color_IsActive] DEFAULT (1)
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Colors_ColorName' AND object_id = OBJECT_ID(N'[dbo].[Color]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Colors_ColorName] ON [dbo].[Color] ([ColorName]);
GO

-- 12. Supplier
IF OBJECT_ID(N'[dbo].[Supplier]', N'U') IS NULL
CREATE TABLE [dbo].[Supplier] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [SupplierCode] NVARCHAR(50) NOT NULL,
    [SupplierName] NVARCHAR(200) NOT NULL,
    [ContactName] NVARCHAR(100) NULL,
    [Phone] NVARCHAR(20) NULL,
    [Email] NVARCHAR(100) NULL,
    [Address] NVARCHAR(300) NULL,
    [TaxCode] NVARCHAR(50) NULL,
    [Notes] NVARCHAR(500) NULL,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Supplier_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Supplier_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Suppliers_SupplierCode' AND object_id = OBJECT_ID(N'[dbo].[Supplier]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Suppliers_SupplierCode] ON [dbo].[Supplier] ([SupplierCode]);
GO

-- 13. Collection
IF OBJECT_ID(N'[dbo].[Collection]', N'U') IS NULL
CREATE TABLE [dbo].[Collection] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [ImageUrl] NVARCHAR(255) NULL,
    [Slug] NVARCHAR(200) NULL,
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_Collection_DisplayOrder] DEFAULT (0),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Collection_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Collection_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL
);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Collections_Slug' AND object_id = OBJECT_ID(N'[dbo].[Collection]'))
    CREATE NONCLUSTERED INDEX [IX_Collections_Slug] ON [dbo].[Collection] ([Slug]);
GO

-- 14. Product
IF OBJECT_ID(N'[dbo].[Product]', N'U') IS NULL
CREATE TABLE [dbo].[Product] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductName] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(MAX) NULL,
    [Price] DECIMAL(18, 2) NOT NULL,
    [DiscountPrice] DECIMAL(18, 2) NULL,
    [CategoryId] INT NOT NULL,
    [BrandId] INT NULL,
    [MaterialId] INT NULL,
    [TargetGender] NVARCHAR(30) NULL,
    [Season] NVARCHAR(50) NULL,
    [ImageUrl] NVARCHAR(255) NULL,
    [Detail1] NVARCHAR(255) NULL,
    [Detail2] NVARCHAR(255) NULL,
    [Stock] INT NOT NULL CONSTRAINT [DF_Product_Stock] DEFAULT (0),
    [Featured] BIT NOT NULL CONSTRAINT [DF_Product_Featured] DEFAULT (0),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Product_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Product_CreatedDate] DEFAULT (GETDATE()),
    [Slug] NVARCHAR(200) NULL,
    [MetaTitle] NVARCHAR(200) NULL,
    [MetaDescription] NVARCHAR(500) NULL,
    [SKU] NVARCHAR(50) NULL,
    [Barcode] NVARCHAR(50) NULL,
    [CostPrice] DECIMAL(18, 2) NULL,
    [LowStockThreshold] INT NOT NULL CONSTRAINT [DF_Product_LowStockThreshold] DEFAULT (10),
    [UpdatedDate] DATETIME NULL,
    [RowVersion] ROWVERSION NOT NULL,
    CONSTRAINT [FK_Product_Category] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Category]([Id]),
    CONSTRAINT [FK_Product_Brand] FOREIGN KEY ([BrandId]) REFERENCES [dbo].[Brand]([Id]),
    CONSTRAINT [FK_Product_Material] FOREIGN KEY ([MaterialId]) REFERENCES [dbo].[Material]([Id]),
    CONSTRAINT [CK_Product_Price] CHECK ([Price] >= 0),
    CONSTRAINT [CK_Product_Stock] CHECK ([Stock] >= 0)
);
CREATE NONCLUSTERED INDEX [IX_Products_CategoryId] ON [dbo].[Product] ([CategoryId]);
CREATE NONCLUSTERED INDEX [IX_Products_BrandId] ON [dbo].[Product] ([BrandId]);
CREATE NONCLUSTERED INDEX [IX_Products_MaterialId] ON [dbo].[Product] ([MaterialId]);
CREATE NONCLUSTERED INDEX [IX_Products_TargetGender] ON [dbo].[Product] ([TargetGender]);
CREATE NONCLUSTERED INDEX [IX_Products_Featured] ON [dbo].[Product] ([Featured]);
CREATE NONCLUSTERED INDEX [IX_Products_IsActive] ON [dbo].[Product] ([IsActive]);
CREATE NONCLUSTERED INDEX [IX_Products_CreatedDate] ON [dbo].[Product] ([CreatedDate]);
CREATE NONCLUSTERED INDEX [IX_Products_Slug] ON [dbo].[Product] ([Slug]);
CREATE NONCLUSTERED INDEX [IX_Products_SKU] ON [dbo].[Product] ([SKU]);
GO

-- 15. ProductVariant
IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NULL
CREATE TABLE [dbo].[ProductVariant] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductId] INT NOT NULL,
    [SKU] NVARCHAR(50) NULL,
    [Barcode] NVARCHAR(50) NULL,
    [SizeId] INT NULL,
    [ColorId] INT NULL,
    [Size] NVARCHAR(50) NULL,
    [Color] NVARCHAR(50) NULL,
    [VariantName] NVARCHAR(100) NULL,
    [Price] DECIMAL(18, 2) NULL,
    [Stock] INT NOT NULL CONSTRAINT [DF_ProductVariant_Stock] DEFAULT (0),
    [ImageUrl] NVARCHAR(255) NULL,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_ProductVariant_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ProductVariant_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    [RowVersion] ROWVERSION NOT NULL,
    CONSTRAINT [FK_ProductVariant_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ProductVariant_Size] FOREIGN KEY ([SizeId]) REFERENCES [dbo].[Size]([Id]),
    CONSTRAINT [FK_ProductVariant_Color] FOREIGN KEY ([ColorId]) REFERENCES [dbo].[Color]([Id]),
    CONSTRAINT [CK_ProductVariant_Stock] CHECK ([Stock] >= 0)
);
CREATE NONCLUSTERED INDEX [IX_ProductVariants_ProductId_SizeId_ColorId] ON [dbo].[ProductVariant] ([ProductId], [SizeId], [ColorId]);
CREATE UNIQUE NONCLUSTERED INDEX [UX_ProductVariant_Product_Size_Color] ON [dbo].[ProductVariant] ([ProductId], [SizeId], [ColorId]) WHERE [SizeId] IS NOT NULL AND [ColorId] IS NOT NULL;
GO

-- 16. ProductImage
IF OBJECT_ID(N'[dbo].[ProductImage]', N'U') IS NULL
CREATE TABLE [dbo].[ProductImage] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductId] INT NOT NULL,
    [ColorId] INT NULL,
    [ProductVariantId] INT NULL,
    [ImageUrl] NVARCHAR(255) NOT NULL,
    [AltText] NVARCHAR(255) NULL,
    [IsPrimary] BIT NOT NULL CONSTRAINT [DF_ProductImage_IsPrimary] DEFAULT (0),
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_ProductImage_DisplayOrder] DEFAULT (0),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ProductImage_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_ProductImage_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ProductImage_Color] FOREIGN KEY ([ColorId]) REFERENCES [dbo].[Color]([Id]),
    CONSTRAINT [FK_ProductImage_ProductVariant] FOREIGN KEY ([ProductVariantId]) REFERENCES [dbo].[ProductVariant]([Id])
);
CREATE NONCLUSTERED INDEX [IX_ProductImages_ProductId] ON [dbo].[ProductImage] ([ProductId]);
GO

-- 17. ProductCollection
IF OBJECT_ID(N'[dbo].[ProductCollection]', N'U') IS NULL
CREATE TABLE [dbo].[ProductCollection] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductId] INT NOT NULL,
    [CollectionId] INT NOT NULL,
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_ProductCollection_DisplayOrder] DEFAULT (0),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ProductCollection_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_ProductCollection_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ProductCollection_Collection] FOREIGN KEY ([CollectionId]) REFERENCES [dbo].[Collection]([Id]) ON DELETE CASCADE
);
CREATE UNIQUE NONCLUSTERED INDEX [IX_ProductCollections_ProductId_CollectionId] ON [dbo].[ProductCollection] ([ProductId], [CollectionId]);
GO

-- 18. Wishlist
IF OBJECT_ID(N'[dbo].[Wishlist]', N'U') IS NULL
CREATE TABLE [dbo].[Wishlist] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [UserId] INT NOT NULL,
    [ProductId] INT NOT NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Wishlist_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_Wishlist_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_Wishlist_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]) ON DELETE CASCADE
);
CREATE UNIQUE NONCLUSTERED INDEX [IX_Wishlists_UserId_ProductId] ON [dbo].[Wishlist] ([UserId], [ProductId]);
GO

-- 19. Cart
IF OBJECT_ID(N'[dbo].[Cart]', N'U') IS NULL
CREATE TABLE [dbo].[Cart] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [UserId] INT NOT NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Cart_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_Cart_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id]) ON DELETE CASCADE
);
CREATE UNIQUE NONCLUSTERED INDEX [IX_Carts_UserId] ON [dbo].[Cart] ([UserId]);
GO

-- 20. CartItem
IF OBJECT_ID(N'[dbo].[CartItem]', N'U') IS NULL
CREATE TABLE [dbo].[CartItem] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [CartId] INT NOT NULL,
    [ProductId] INT NOT NULL,
    [ProductVariantId] INT NULL,
    [Quantity] INT NOT NULL,
    [AddedDate] DATETIME NOT NULL CONSTRAINT [DF_CartItem_AddedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_CartItem_Cart] FOREIGN KEY ([CartId]) REFERENCES [dbo].[Cart]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_CartItem_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]),
    CONSTRAINT [FK_CartItem_ProductVariant] FOREIGN KEY ([ProductVariantId]) REFERENCES [dbo].[ProductVariant]([Id])
);
CREATE NONCLUSTERED INDEX [IX_CartItems_CartId_ProductId_ProductVariantId] ON [dbo].[CartItem] ([CartId], [ProductId], [ProductVariantId]);
CREATE UNIQUE NONCLUSTERED INDEX [UX_CartItem_Cart_Product_Variant] ON [dbo].[CartItem] ([CartId], [ProductId], [ProductVariantId]) WHERE [ProductVariantId] IS NOT NULL;
CREATE UNIQUE NONCLUSTERED INDEX [UX_CartItem_Cart_Product_NoVariant] ON [dbo].[CartItem] ([CartId], [ProductId]) WHERE [ProductVariantId] IS NULL;
GO

-- 21. Order
IF OBJECT_ID(N'[dbo].[Order]', N'U') IS NULL
CREATE TABLE [dbo].[Order] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [UserId] INT NOT NULL,
    [OrderDate] DATETIME NOT NULL CONSTRAINT [DF_Order_OrderDate] DEFAULT (GETDATE()),
    [TotalAmount] DECIMAL(18, 2) NOT NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Order_Status] DEFAULT (N'Pending'),
    [ShippingAddress] NVARCHAR(500) NOT NULL,
    [PaymentMethod] NVARCHAR(50) NULL,
    [Notes] NVARCHAR(500) NULL,
    [RecipientPhone] NVARCHAR(20) NULL,
    [RecipientName] NVARCHAR(100) NULL,
    [ApprovedDate] DATETIME NULL,
    [PackedDate] DATETIME NULL,
    [ShippedDate] DATETIME NULL,
    [CompletedDate] DATETIME NULL,
    [CancelledDate] DATETIME NULL,
    [CancellationReason] NVARCHAR(500) NULL,
    [ShippingFee] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_Order_ShippingFee] DEFAULT (0),
    [DiscountAmount] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_Order_DiscountAmount] DEFAULT (0),
    [CouponCode] NVARCHAR(50) NULL,
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_Order_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id])
);
CREATE NONCLUSTERED INDEX [IX_Orders_UserId] ON [dbo].[Order] ([UserId]);
CREATE NONCLUSTERED INDEX [IX_Orders_OrderDate] ON [dbo].[Order] ([OrderDate]);
CREATE NONCLUSTERED INDEX [IX_Orders_Status] ON [dbo].[Order] ([Status]);
GO

-- 22. OrderDetail
IF OBJECT_ID(N'[dbo].[OrderDetail]', N'U') IS NULL
CREATE TABLE [dbo].[OrderDetail] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [OrderId] INT NOT NULL,
    [ProductId] INT NOT NULL,
    [ProductVariantId] INT NULL,
    [Size] NVARCHAR(50) NULL,
    [Color] NVARCHAR(50) NULL,
    [Quantity] INT NOT NULL,
    [UnitPrice] DECIMAL(18, 2) NOT NULL,
    [SubTotal] DECIMAL(18, 2) NOT NULL,
    [CostPrice] DECIMAL(18, 2) NULL,
    CONSTRAINT [FK_OrderDetail_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_OrderDetail_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]),
    CONSTRAINT [FK_OrderDetail_ProductVariant] FOREIGN KEY ([ProductVariantId]) REFERENCES [dbo].[ProductVariant]([Id]),
    CONSTRAINT [CK_OrderDetail_Quantity] CHECK ([Quantity] > 0)
);
GO

-- 23. Payment
IF OBJECT_ID(N'[dbo].[Payment]', N'U') IS NULL
CREATE TABLE [dbo].[Payment] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [OrderId] INT NOT NULL,
    [PaymentMethod] NVARCHAR(50) NOT NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Payment_Status] DEFAULT (N'Pending'),
    [Amount] DECIMAL(18, 2) NOT NULL,
    [TransactionId] NVARCHAR(100) NULL,
    [ReferenceCode] NVARCHAR(100) NULL,
    [Notes] NVARCHAR(500) NULL,
    [PaidDate] DATETIME NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Payment_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_Payment_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id])
);
CREATE NONCLUSTERED INDEX [IX_Payments_OrderId] ON [dbo].[Payment] ([OrderId]);
CREATE NONCLUSTERED INDEX [IX_Payments_Status] ON [dbo].[Payment] ([Status]);
CREATE NONCLUSTERED INDEX [IX_Payments_TransactionId] ON [dbo].[Payment] ([TransactionId]);
CREATE UNIQUE NONCLUSTERED INDEX [UX_Payment_TransactionId] ON [dbo].[Payment] ([TransactionId]) WHERE [TransactionId] IS NOT NULL;
GO

-- 24. Shipment
IF OBJECT_ID(N'[dbo].[Shipment]', N'U') IS NULL
CREATE TABLE [dbo].[Shipment] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [OrderId] INT NOT NULL,
    [ShippingCompany] NVARCHAR(100) NULL,
    [TrackingNumber] NVARCHAR(100) NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Shipment_Status] DEFAULT (N'Pending'),
    [ShippingFee] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_Shipment_ShippingFee] DEFAULT (0),
    [ShippingAddress] NVARCHAR(500) NULL,
    [RecipientPhone] NVARCHAR(20) NULL,
    [RecipientName] NVARCHAR(100) NULL,
    [PackedDate] DATETIME NULL,
    [ShippedDate] DATETIME NULL,
    [DeliveredDate] DATETIME NULL,
    [Notes] NVARCHAR(500) NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Shipment_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_Shipment_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id])
);
GO

-- 25. Return
IF OBJECT_ID(N'[dbo].[Return]', N'U') IS NULL
CREATE TABLE [dbo].[Return] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [OrderId] INT NOT NULL,
    [ReturnType] NVARCHAR(50) NOT NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Return_Status] DEFAULT (N'Requested'),
    [Reason] NVARCHAR(500) NOT NULL,
    [Description] NVARCHAR(1000) NULL,
    [ReturnTrackingNumber] NVARCHAR(100) NULL,
    [Notes] NVARCHAR(500) NULL,
    [ProcessedByUserId] INT NULL,
    [RequestedDate] DATETIME NOT NULL CONSTRAINT [DF_Return_RequestedDate] DEFAULT (GETDATE()),
    [ApprovedDate] DATETIME NULL,
    [ReceivedDate] DATETIME NULL,
    [CompletedDate] DATETIME NULL,
    CONSTRAINT [FK_Return_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id]),
    CONSTRAINT [FK_Return_ProcessedBy] FOREIGN KEY ([ProcessedByUserId]) REFERENCES [dbo].[User]([Id])
);
GO

-- 26. Refund
IF OBJECT_ID(N'[dbo].[Refund]', N'U') IS NULL
CREATE TABLE [dbo].[Refund] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [OrderId] INT NOT NULL,
    [PaymentId] INT NULL,
    [Amount] DECIMAL(18, 2) NOT NULL,
    [RefundType] NVARCHAR(50) NOT NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_Refund_Status] DEFAULT (N'Pending'),
    [Reason] NVARCHAR(500) NULL,
    [RefundTransactionId] NVARCHAR(100) NULL,
    [Notes] NVARCHAR(500) NULL,
    [ProcessedByUserId] INT NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Refund_CreatedDate] DEFAULT (GETDATE()),
    [CompletedDate] DATETIME NULL,
    CONSTRAINT [FK_Refund_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id]),
    CONSTRAINT [FK_Refund_Payment] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[Payment]([Id]),
    CONSTRAINT [FK_Refund_ProcessedBy] FOREIGN KEY ([ProcessedByUserId]) REFERENCES [dbo].[User]([Id])
);
GO

-- 27. StockReceipt
IF OBJECT_ID(N'[dbo].[StockReceipt]', N'U') IS NULL
CREATE TABLE [dbo].[StockReceipt] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ReceiptCode] NVARCHAR(50) NOT NULL,
    [SupplierId] INT NOT NULL,
    [ReceivedByUserId] INT NULL,
    [ReceiptDate] DATETIME NOT NULL CONSTRAINT [DF_StockReceipt_ReceiptDate] DEFAULT (GETDATE()),
    [TotalAmount] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_StockReceipt_TotalAmount] DEFAULT (0),
    [Status] NVARCHAR(30) NOT NULL CONSTRAINT [DF_StockReceipt_Status] DEFAULT (N'Draft'),
    [Notes] NVARCHAR(500) NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_StockReceipt_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_StockReceipt_Supplier] FOREIGN KEY ([SupplierId]) REFERENCES [dbo].[Supplier]([Id]),
    CONSTRAINT [FK_StockReceipt_User] FOREIGN KEY ([ReceivedByUserId]) REFERENCES [dbo].[User]([Id])
);
CREATE UNIQUE NONCLUSTERED INDEX [IX_StockReceipts_ReceiptCode] ON [dbo].[StockReceipt] ([ReceiptCode]);
CREATE NONCLUSTERED INDEX [IX_StockReceipts_SupplierId] ON [dbo].[StockReceipt] ([SupplierId]);
GO

-- 28. StockReceiptDetail
IF OBJECT_ID(N'[dbo].[StockReceiptDetail]', N'U') IS NULL
CREATE TABLE [dbo].[StockReceiptDetail] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [StockReceiptId] INT NOT NULL,
    [ProductId] INT NOT NULL,
    [ProductVariantId] INT NULL,
    [Quantity] INT NOT NULL,
    [UnitCost] DECIMAL(18, 2) NOT NULL,
    [SubTotal] DECIMAL(18, 2) NOT NULL,
    CONSTRAINT [FK_StockReceiptDetail_StockReceipt] FOREIGN KEY ([StockReceiptId]) REFERENCES [dbo].[StockReceipt]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_StockReceiptDetail_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]),
    CONSTRAINT [FK_StockReceiptDetail_ProductVariant] FOREIGN KEY ([ProductVariantId]) REFERENCES [dbo].[ProductVariant]([Id])
);
GO

-- 29. InventoryTransaction
IF OBJECT_ID(N'[dbo].[InventoryTransaction]', N'U') IS NULL
CREATE TABLE [dbo].[InventoryTransaction] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductId] INT NOT NULL,
    [ProductVariantId] INT NULL,
    [TransactionType] NVARCHAR(50) NOT NULL,
    [Quantity] INT NOT NULL,
    [Reason] NVARCHAR(500) NULL,
    [ReferenceCode] NVARCHAR(100) NULL,
    [OrderId] INT NULL,
    [StockReceiptId] INT NULL,
    [UnitCost] DECIMAL(18, 2) NULL,
    [CreatedByUserId] INT NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_InventoryTransaction_CreatedDate] DEFAULT (GETDATE()),
    [Notes] NVARCHAR(500) NULL,
    CONSTRAINT [FK_InventoryTransaction_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]),
    CONSTRAINT [FK_InventoryTransaction_ProductVariant] FOREIGN KEY ([ProductVariantId]) REFERENCES [dbo].[ProductVariant]([Id]),
    CONSTRAINT [FK_InventoryTransaction_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id]),
    CONSTRAINT [FK_InventoryTransaction_StockReceipt] FOREIGN KEY ([StockReceiptId]) REFERENCES [dbo].[StockReceipt]([Id]),
    CONSTRAINT [FK_InventoryTransaction_User] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[User]([Id])
);
CREATE NONCLUSTERED INDEX [IX_InventoryTransactions_ProductId] ON [dbo].[InventoryTransaction] ([ProductId]);
CREATE NONCLUSTERED INDEX [IX_InventoryTransactions_TransactionType] ON [dbo].[InventoryTransaction] ([TransactionType]);
CREATE NONCLUSTERED INDEX [IX_InventoryTransactions_CreatedDate] ON [dbo].[InventoryTransaction] ([CreatedDate]);
GO

-- 30. Promotion
IF OBJECT_ID(N'[dbo].[Promotion]', N'U') IS NULL
CREATE TABLE [dbo].[Promotion] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR(200) NOT NULL,
    [Description] NVARCHAR(500) NULL,
    [PromotionType] NVARCHAR(50) NOT NULL,
    [DiscountPercentage] DECIMAL(18, 2) NULL,
    [DiscountAmount] DECIMAL(18, 2) NULL,
    [MinimumOrderAmount] DECIMAL(18, 2) NULL,
    [MaximumDiscountAmount] DECIMAL(18, 2) NULL,
    [StartDate] DATETIME NOT NULL,
    [EndDate] DATETIME NOT NULL,
    [UsageLimit] INT NULL,
    [UsedCount] INT NOT NULL CONSTRAINT [DF_Promotion_UsedCount] DEFAULT (0),
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Promotion_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Promotion_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL
);
GO

-- 31. PromotionTarget
IF OBJECT_ID(N'[dbo].[PromotionTarget]', N'U') IS NULL
CREATE TABLE [dbo].[PromotionTarget] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [PromotionId] INT NOT NULL,
    [TargetType] NVARCHAR(30) NOT NULL,
    [TargetId] INT NULL,
    CONSTRAINT [FK_PromotionTarget_Promotion] FOREIGN KEY ([PromotionId]) REFERENCES [dbo].[Promotion]([Id]) ON DELETE CASCADE
);
CREATE NONCLUSTERED INDEX [IX_PromotionTargets_PromotionId_Target] ON [dbo].[PromotionTarget] ([PromotionId], [TargetType], [TargetId]);
GO

-- 32. Coupon
IF OBJECT_ID(N'[dbo].[Coupon]', N'U') IS NULL
CREATE TABLE [dbo].[Coupon] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Code] NVARCHAR(50) NOT NULL,
    [Name] NVARCHAR(200) NULL,
    [Description] NVARCHAR(500) NULL,
    [DiscountType] NVARCHAR(50) NOT NULL,
    [DiscountPercentage] DECIMAL(18, 2) NULL,
    [DiscountAmount] DECIMAL(18, 2) NULL,
    [MinimumOrderAmount] DECIMAL(18, 2) NULL,
    [MaximumDiscountAmount] DECIMAL(18, 2) NULL,
    [StartDate] DATETIME NOT NULL,
    [EndDate] DATETIME NOT NULL,
    [UsageLimit] INT NULL,
    [UsedCount] INT NOT NULL CONSTRAINT [DF_Coupon_UsedCount] DEFAULT (0),
    [UsageLimitPerUser] INT NULL,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_Coupon_IsActive] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Coupon_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    [RowVersion] ROWVERSION NOT NULL,
    CONSTRAINT [CK_Coupon_Dates] CHECK ([EndDate] > [StartDate])
);
CREATE UNIQUE NONCLUSTERED INDEX [IX_Coupons_Code] ON [dbo].[Coupon] ([Code]);
CREATE NONCLUSTERED INDEX [IX_Coupons_IsActive] ON [dbo].[Coupon] ([IsActive]);
GO

-- 33. CouponUsage
IF OBJECT_ID(N'[dbo].[CouponUsage]', N'U') IS NULL
CREATE TABLE [dbo].[CouponUsage] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [CouponId] INT NOT NULL,
    [OrderId] INT NOT NULL,
    [UserId] INT NOT NULL,
    [DiscountAmount] DECIMAL(18, 2) NOT NULL,
    [UsedDate] DATETIME NOT NULL CONSTRAINT [DF_CouponUsage_UsedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_CouponUsage_Coupon] FOREIGN KEY ([CouponId]) REFERENCES [dbo].[Coupon]([Id]),
    CONSTRAINT [FK_CouponUsage_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id]),
    CONSTRAINT [FK_CouponUsage_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id])
);
GO

-- 34. ProductReview
IF OBJECT_ID(N'[dbo].[ProductReview]', N'U') IS NULL
CREATE TABLE [dbo].[ProductReview] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductId] INT NOT NULL,
    [UserId] INT NOT NULL,
    [OrderId] INT NULL,
    [Rating] INT NOT NULL,
    [Title] NVARCHAR(200) NULL,
    [ReviewText] NVARCHAR(2000) NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_ProductReview_Status] DEFAULT (N'Pending'),
    [IsVerifiedPurchase] BIT NOT NULL CONSTRAINT [DF_ProductReview_IsVerifiedPurchase] DEFAULT (0),
    [HelpfulCount] INT NOT NULL CONSTRAINT [DF_ProductReview_HelpfulCount] DEFAULT (0),
    [NotHelpfulCount] INT NOT NULL CONSTRAINT [DF_ProductReview_NotHelpfulCount] DEFAULT (0),
    [ReportCount] INT NOT NULL CONSTRAINT [DF_ProductReview_ReportCount] DEFAULT (0),
    [AdminNotes] NVARCHAR(500) NULL,
    [ReviewedByUserId] INT NULL,
    [ReviewedDate] DATETIME NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ProductReview_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_ProductReview_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]),
    CONSTRAINT [FK_ProductReview_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id]),
    CONSTRAINT [FK_ProductReview_Order] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Order]([Id]),
    CONSTRAINT [FK_ProductReview_ReviewedBy] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [dbo].[User]([Id]),
    CONSTRAINT [CK_ProductReview_Rating] CHECK ([Rating] BETWEEN 1 AND 5)
);
CREATE NONCLUSTERED INDEX [IX_ProductReviews_ProductId] ON [dbo].[ProductReview] ([ProductId]);
CREATE NONCLUSTERED INDEX [IX_ProductReviews_UserId] ON [dbo].[ProductReview] ([UserId]);
CREATE NONCLUSTERED INDEX [IX_ProductReviews_Status] ON [dbo].[ProductReview] ([Status]);
CREATE NONCLUSTERED INDEX [IX_ProductReviews_Rating] ON [dbo].[ProductReview] ([Rating]);
CREATE NONCLUSTERED INDEX [IX_ProductReviews_ProductId_UserId] ON [dbo].[ProductReview] ([ProductId], [UserId]);
GO

-- 35. ReviewImage
IF OBJECT_ID(N'[dbo].[ReviewImage]', N'U') IS NULL
CREATE TABLE [dbo].[ReviewImage] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductReviewId] INT NOT NULL,
    [ImageUrl] NVARCHAR(500) NOT NULL,
    [FileName] NVARCHAR(200) NULL,
    [DisplayOrder] INT NOT NULL CONSTRAINT [DF_ReviewImage_DisplayOrder] DEFAULT (0),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ReviewImage_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_ReviewImage_ProductReview] FOREIGN KEY ([ProductReviewId]) REFERENCES [dbo].[ProductReview]([Id]) ON DELETE CASCADE
);
GO

-- 36. ReviewComment
IF OBJECT_ID(N'[dbo].[ReviewComment]', N'U') IS NULL
CREATE TABLE [dbo].[ReviewComment] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductReviewId] INT NOT NULL,
    [UserId] INT NOT NULL,
    [CommentText] NVARCHAR(1000) NOT NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_ReviewComment_Status] DEFAULT (N'Approved'),
    [IsAdminReply] BIT NOT NULL CONSTRAINT [DF_ReviewComment_IsAdminReply] DEFAULT (0),
    [ParentCommentId] INT NULL,
    [ReportCount] INT NOT NULL CONSTRAINT [DF_ReviewComment_ReportCount] DEFAULT (0),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ReviewComment_CreatedDate] DEFAULT (GETDATE()),
    [UpdatedDate] DATETIME NULL,
    CONSTRAINT [FK_ReviewComment_ProductReview] FOREIGN KEY ([ProductReviewId]) REFERENCES [dbo].[ProductReview]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ReviewComment_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id]),
    CONSTRAINT [FK_ReviewComment_ParentComment] FOREIGN KEY ([ParentCommentId]) REFERENCES [dbo].[ReviewComment]([Id])
);
CREATE NONCLUSTERED INDEX [IX_ReviewComments_ProductReviewId] ON [dbo].[ReviewComment] ([ProductReviewId]);
CREATE NONCLUSTERED INDEX [IX_ReviewComments_Status] ON [dbo].[ReviewComment] ([Status]);
GO

-- 37. ReviewHelpful
IF OBJECT_ID(N'[dbo].[ReviewHelpful]', N'U') IS NULL
CREATE TABLE [dbo].[ReviewHelpful] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductReviewId] INT NOT NULL,
    [UserId] INT NOT NULL,
    [IsHelpful] BIT NOT NULL CONSTRAINT [DF_ReviewHelpful_IsHelpful] DEFAULT (1),
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ReviewHelpful_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_ReviewHelpful_ProductReview] FOREIGN KEY ([ProductReviewId]) REFERENCES [dbo].[ProductReview]([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ReviewHelpful_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id])
);
CREATE UNIQUE NONCLUSTERED INDEX [IX_ReviewHelpfuls_ProductReviewId_UserId] ON [dbo].[ReviewHelpful] ([ProductReviewId], [UserId]);
GO

-- 38. ReviewReport
IF OBJECT_ID(N'[dbo].[ReviewReport]', N'U') IS NULL
CREATE TABLE [dbo].[ReviewReport] (
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [ProductReviewId] INT NULL,
    [ReviewCommentId] INT NULL,
    [UserId] INT NOT NULL,
    [ReportType] NVARCHAR(50) NOT NULL,
    [Reason] NVARCHAR(500) NOT NULL,
    [Description] NVARCHAR(1000) NULL,
    [Status] NVARCHAR(50) NOT NULL CONSTRAINT [DF_ReviewReport_Status] DEFAULT (N'Pending'),
    [ReviewedByUserId] INT NULL,
    [AdminNotes] NVARCHAR(500) NULL,
    [ReviewedDate] DATETIME NULL,
    [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_ReviewReport_CreatedDate] DEFAULT (GETDATE()),
    CONSTRAINT [FK_ReviewReport_ProductReview] FOREIGN KEY ([ProductReviewId]) REFERENCES [dbo].[ProductReview]([Id]),
    CONSTRAINT [FK_ReviewReport_ReviewComment] FOREIGN KEY ([ReviewCommentId]) REFERENCES [dbo].[ReviewComment]([Id]),
    CONSTRAINT [FK_ReviewReport_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id]),
    CONSTRAINT [FK_ReviewReport_ReviewedBy] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [dbo].[User]([Id])
);
CREATE NONCLUSTERED INDEX [IX_ReviewReports_Status] ON [dbo].[ReviewReport] ([Status]);
CREATE NONCLUSTERED INDEX [IX_ReviewReports_ReportType] ON [dbo].[ReviewReport] ([ReportType]);
GO
