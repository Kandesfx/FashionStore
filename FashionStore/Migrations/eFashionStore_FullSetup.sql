-- ============================================================================
-- eFashionStore - FULL DATABASE SETUP SCRIPT (1-FILE CHO BÁO CÁO & CÀI ĐẶT)
-- Gộp đồng bộ 000 + 002 + 003 + 004 + 005 (Idempotent - Chạy lại an toàn)
-- ============================================================================
IF DB_ID(N'eFashionStore') IS NULL
BEGIN
    CREATE DATABASE [eFashionStore];
END
GO
USE [eFashionStore];
GO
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_CategoryId' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_CategoryId] ON [dbo].[Product] ([CategoryId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_BrandId' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_BrandId] ON [dbo].[Product] ([BrandId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_MaterialId' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_MaterialId] ON [dbo].[Product] ([MaterialId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_TargetGender' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_TargetGender] ON [dbo].[Product] ([TargetGender]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_Featured' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_Featured] ON [dbo].[Product] ([Featured]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_IsActive' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_IsActive] ON [dbo].[Product] ([IsActive]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_CreatedDate' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_CreatedDate] ON [dbo].[Product] ([CreatedDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_Slug' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
    CREATE NONCLUSTERED INDEX [IX_Products_Slug] ON [dbo].[Product] ([Slug]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_SKU' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductVariants_ProductId_SizeId_ColorId' AND object_id = OBJECT_ID(N'[dbo].[ProductVariant]'))
    CREATE NONCLUSTERED INDEX [IX_ProductVariants_ProductId_SizeId_ColorId] ON [dbo].[ProductVariant] ([ProductId], [SizeId], [ColorId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ProductVariant_Product_Size_Color' AND object_id = OBJECT_ID(N'[dbo].[ProductVariant]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductImages_ProductId' AND object_id = OBJECT_ID(N'[dbo].[ProductImage]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductCollections_ProductId_CollectionId' AND object_id = OBJECT_ID(N'[dbo].[ProductCollection]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Wishlists_UserId_ProductId' AND object_id = OBJECT_ID(N'[dbo].[Wishlist]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Carts_UserId' AND object_id = OBJECT_ID(N'[dbo].[Cart]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CartItems_CartId_ProductId_ProductVariantId' AND object_id = OBJECT_ID(N'[dbo].[CartItem]'))
    CREATE NONCLUSTERED INDEX [IX_CartItems_CartId_ProductId_ProductVariantId] ON [dbo].[CartItem] ([CartId], [ProductId], [ProductVariantId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CartItem_Cart_Product_Variant' AND object_id = OBJECT_ID(N'[dbo].[CartItem]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_CartItem_Cart_Product_Variant] ON [dbo].[CartItem] ([CartId], [ProductId], [ProductVariantId]) WHERE [ProductVariantId] IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CartItem_Cart_Product_NoVariant' AND object_id = OBJECT_ID(N'[dbo].[CartItem]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_UserId' AND object_id = OBJECT_ID(N'[dbo].[Order]'))
    CREATE NONCLUSTERED INDEX [IX_Orders_UserId] ON [dbo].[Order] ([UserId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_OrderDate' AND object_id = OBJECT_ID(N'[dbo].[Order]'))
    CREATE NONCLUSTERED INDEX [IX_Orders_OrderDate] ON [dbo].[Order] ([OrderDate]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Orders_Status' AND object_id = OBJECT_ID(N'[dbo].[Order]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payments_OrderId' AND object_id = OBJECT_ID(N'[dbo].[Payment]'))
    CREATE NONCLUSTERED INDEX [IX_Payments_OrderId] ON [dbo].[Payment] ([OrderId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payments_Status' AND object_id = OBJECT_ID(N'[dbo].[Payment]'))
    CREATE NONCLUSTERED INDEX [IX_Payments_Status] ON [dbo].[Payment] ([Status]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Payments_TransactionId' AND object_id = OBJECT_ID(N'[dbo].[Payment]'))
    CREATE NONCLUSTERED INDEX [IX_Payments_TransactionId] ON [dbo].[Payment] ([TransactionId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Payment_TransactionId' AND object_id = OBJECT_ID(N'[dbo].[Payment]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StockReceipts_ReceiptCode' AND object_id = OBJECT_ID(N'[dbo].[StockReceipt]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_StockReceipts_ReceiptCode] ON [dbo].[StockReceipt] ([ReceiptCode]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_StockReceipts_SupplierId' AND object_id = OBJECT_ID(N'[dbo].[StockReceipt]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryTransactions_ProductId' AND object_id = OBJECT_ID(N'[dbo].[InventoryTransaction]'))
    CREATE NONCLUSTERED INDEX [IX_InventoryTransactions_ProductId] ON [dbo].[InventoryTransaction] ([ProductId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryTransactions_TransactionType' AND object_id = OBJECT_ID(N'[dbo].[InventoryTransaction]'))
    CREATE NONCLUSTERED INDEX [IX_InventoryTransactions_TransactionType] ON [dbo].[InventoryTransaction] ([TransactionType]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_InventoryTransactions_CreatedDate' AND object_id = OBJECT_ID(N'[dbo].[InventoryTransaction]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PromotionTargets_PromotionId_Target' AND object_id = OBJECT_ID(N'[dbo].[PromotionTarget]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Coupons_Code' AND object_id = OBJECT_ID(N'[dbo].[Coupon]'))
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Coupons_Code] ON [dbo].[Coupon] ([Code]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Coupons_IsActive' AND object_id = OBJECT_ID(N'[dbo].[Coupon]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductReviews_ProductId' AND object_id = OBJECT_ID(N'[dbo].[ProductReview]'))
    CREATE NONCLUSTERED INDEX [IX_ProductReviews_ProductId] ON [dbo].[ProductReview] ([ProductId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductReviews_UserId' AND object_id = OBJECT_ID(N'[dbo].[ProductReview]'))
    CREATE NONCLUSTERED INDEX [IX_ProductReviews_UserId] ON [dbo].[ProductReview] ([UserId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductReviews_Status' AND object_id = OBJECT_ID(N'[dbo].[ProductReview]'))
    CREATE NONCLUSTERED INDEX [IX_ProductReviews_Status] ON [dbo].[ProductReview] ([Status]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductReviews_Rating' AND object_id = OBJECT_ID(N'[dbo].[ProductReview]'))
    CREATE NONCLUSTERED INDEX [IX_ProductReviews_Rating] ON [dbo].[ProductReview] ([Rating]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductReviews_ProductId_UserId' AND object_id = OBJECT_ID(N'[dbo].[ProductReview]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReviewComments_ProductReviewId' AND object_id = OBJECT_ID(N'[dbo].[ReviewComment]'))
    CREATE NONCLUSTERED INDEX [IX_ReviewComments_ProductReviewId] ON [dbo].[ReviewComment] ([ProductReviewId]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReviewComments_Status' AND object_id = OBJECT_ID(N'[dbo].[ReviewComment]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReviewHelpfuls_ProductReviewId_UserId' AND object_id = OBJECT_ID(N'[dbo].[ReviewHelpful]'))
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
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReviewReports_Status' AND object_id = OBJECT_ID(N'[dbo].[ReviewReport]'))
    CREATE NONCLUSTERED INDEX [IX_ReviewReports_Status] ON [dbo].[ReviewReport] ([Status]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ReviewReports_ReportType' AND object_id = OBJECT_ID(N'[dbo].[ReviewReport]'))
    CREATE NONCLUSTERED INDEX [IX_ReviewReports_ReportType] ON [dbo].[ReviewReport] ([ReportType]);
GO
GO

-- ===== MIGRATION 002 =====
-- Migration 002: Thêm thông tin biến thể sản phẩm vào bảng OrderDetail
IF OBJECT_ID(N'[dbo].[OrderDetail]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.OrderDetail', N'ProductVariantId') IS NULL
    BEGIN
        ALTER TABLE [dbo].[OrderDetail] ADD [ProductVariantId] INT NULL;
    END

    IF COL_LENGTH(N'dbo.OrderDetail', N'Size') IS NULL
    BEGIN
        ALTER TABLE [dbo].[OrderDetail] ADD [Size] NVARCHAR(50) NULL;
    END

    IF COL_LENGTH(N'dbo.OrderDetail', N'Color') IS NULL
    BEGIN
        ALTER TABLE [dbo].[OrderDetail] ADD [Color] NVARCHAR(50) NULL;
    END

    IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OrderDetail_ProductVariant')
    BEGIN
        ALTER TABLE [dbo].[OrderDetail] WITH CHECK
        ADD CONSTRAINT [FK_OrderDetail_ProductVariant]
        FOREIGN KEY ([ProductVariantId]) REFERENCES [dbo].[ProductVariant]([Id]);
    END
END
GO
GO

-- ===== MIGRATION 003 =====
-- Migration 003: Chuẩn hóa danh mục, thuộc tính hàng hóa thời trang, nhập kho NCC & ràng buộc toàn vẹn
-- Script hoàn toàn idempotent (an toàn chạy lại nhiều lần, bảo toàn dữ liệu hiện có)

-- 1. Tạo các bảng mới nếu chưa tồn tại
IF OBJECT_ID(N'[dbo].[Brand]', N'U') IS NULL
BEGIN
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
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Brands_BrandName] ON [dbo].[Brand] ([BrandName]);
END
GO

IF OBJECT_ID(N'[dbo].[Material]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Material] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [MaterialName] NVARCHAR(100) NOT NULL,
        [Description] NVARCHAR(500) NULL,
        [IsActive] BIT NOT NULL CONSTRAINT [DF_Material_IsActive] DEFAULT (1),
        [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Material_CreatedDate] DEFAULT (GETDATE())
    );
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Materials_MaterialName] ON [dbo].[Material] ([MaterialName]);
END
GO

IF OBJECT_ID(N'[dbo].[Size]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Size] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [SizeCode] NVARCHAR(30) NOT NULL,
        [SizeName] NVARCHAR(50) NULL,
        [SizeGroup] NVARCHAR(30) NOT NULL CONSTRAINT [DF_Size_SizeGroup] DEFAULT (N'Top'),
        [DisplayOrder] INT NOT NULL CONSTRAINT [DF_Size_DisplayOrder] DEFAULT (0),
        [IsActive] BIT NOT NULL CONSTRAINT [DF_Size_IsActive] DEFAULT (1)
    );
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Sizes_SizeCode_SizeGroup] ON [dbo].[Size] ([SizeCode], [SizeGroup]);
END
GO

IF OBJECT_ID(N'[dbo].[Color]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Color] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [ColorName] NVARCHAR(50) NOT NULL,
        [HexCode] NVARCHAR(20) NULL,
        [DisplayOrder] INT NOT NULL CONSTRAINT [DF_Color_DisplayOrder] DEFAULT (0),
        [IsActive] BIT NOT NULL CONSTRAINT [DF_Color_IsActive] DEFAULT (1)
    );
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Colors_ColorName] ON [dbo].[Color] ([ColorName]);
END
GO

IF OBJECT_ID(N'[dbo].[ProductImage]', N'U') IS NULL
BEGIN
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
END
GO

IF OBJECT_ID(N'[dbo].[Supplier]', N'U') IS NULL
BEGIN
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
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Suppliers_SupplierCode] ON [dbo].[Supplier] ([SupplierCode]);
END
GO

IF OBJECT_ID(N'[dbo].[StockReceipt]', N'U') IS NULL
BEGIN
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
END
GO

IF OBJECT_ID(N'[dbo].[StockReceiptDetail]', N'U') IS NULL
BEGIN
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
END
GO

IF OBJECT_ID(N'[dbo].[PromotionTarget]', N'U') IS NULL AND OBJECT_ID(N'[dbo].[Promotion]', N'U') IS NOT NULL
BEGIN
    CREATE TABLE [dbo].[PromotionTarget] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [PromotionId] INT NOT NULL,
        [TargetType] NVARCHAR(30) NOT NULL,
        [TargetId] INT NULL,
        CONSTRAINT [FK_PromotionTarget_Promotion] FOREIGN KEY ([PromotionId]) REFERENCES [dbo].[Promotion]([Id]) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX [IX_PromotionTargets_PromotionId_Target] ON [dbo].[PromotionTarget] ([PromotionId], [TargetType], [TargetId]);
END
GO

IF OBJECT_ID(N'[dbo].[Wishlist]', N'U') IS NULL AND OBJECT_ID(N'[dbo].[User]', N'U') IS NOT NULL AND OBJECT_ID(N'[dbo].[Product]', N'U') IS NOT NULL
BEGIN
    CREATE TABLE [dbo].[Wishlist] (
        [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        [UserId] INT NOT NULL,
        [ProductId] INT NOT NULL,
        [CreatedDate] DATETIME NOT NULL CONSTRAINT [DF_Wishlist_CreatedDate] DEFAULT (GETDATE()),
        CONSTRAINT [FK_Wishlist_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[User]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Wishlist_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Product]([Id]) ON DELETE CASCADE
    );
    CREATE UNIQUE NONCLUSTERED INDEX [IX_Wishlists_UserId_ProductId] ON [dbo].[Wishlist] ([UserId], [ProductId]);
END
GO

-- 2. Mở rộng các cột mới trên bảng hiện có
IF OBJECT_ID(N'[dbo].[Product]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.Product', N'BrandId') IS NULL
        ALTER TABLE [dbo].[Product] ADD [BrandId] INT NULL;
    IF COL_LENGTH(N'dbo.Product', N'MaterialId') IS NULL
        ALTER TABLE [dbo].[Product] ADD [MaterialId] INT NULL;
    IF COL_LENGTH(N'dbo.Product', N'TargetGender') IS NULL
        ALTER TABLE [dbo].[Product] ADD [TargetGender] NVARCHAR(30) NULL;
    IF COL_LENGTH(N'dbo.Product', N'Season') IS NULL
        ALTER TABLE [dbo].[Product] ADD [Season] NVARCHAR(50) NULL;
    IF COL_LENGTH(N'dbo.Product', N'RowVersion') IS NULL
        ALTER TABLE [dbo].[Product] ADD [RowVersion] ROWVERSION NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.ProductVariant', N'SizeId') IS NULL
        ALTER TABLE [dbo].[ProductVariant] ADD [SizeId] INT NULL;
    IF COL_LENGTH(N'dbo.ProductVariant', N'ColorId') IS NULL
        ALTER TABLE [dbo].[ProductVariant] ADD [ColorId] INT NULL;
    IF COL_LENGTH(N'dbo.ProductVariant', N'RowVersion') IS NULL
        ALTER TABLE [dbo].[ProductVariant] ADD [RowVersion] ROWVERSION NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[OrderDetail]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.OrderDetail', N'CostPrice') IS NULL
        ALTER TABLE [dbo].[OrderDetail] ADD [CostPrice] DECIMAL(18, 2) NULL;
END
GO

IF OBJECT_ID(N'[dbo].[InventoryTransaction]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.InventoryTransaction', N'StockReceiptId') IS NULL
        ALTER TABLE [dbo].[InventoryTransaction] ADD [StockReceiptId] INT NULL;
    IF COL_LENGTH(N'dbo.InventoryTransaction', N'UnitCost') IS NULL
        ALTER TABLE [dbo].[InventoryTransaction] ADD [UnitCost] DECIMAL(18, 2) NULL;
END
GO

IF OBJECT_ID(N'[dbo].[Coupon]', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.Coupon', N'RowVersion') IS NULL
        ALTER TABLE [dbo].[Coupon] ADD [RowVersion] ROWVERSION NOT NULL;
END
GO

-- 3. Khóa ngoại & Index bổ sung cho các cột mới
IF OBJECT_ID(N'[dbo].[Product]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Product_Brand')
        ALTER TABLE [dbo].[Product] WITH CHECK ADD CONSTRAINT [FK_Product_Brand] FOREIGN KEY ([BrandId]) REFERENCES [dbo].[Brand]([Id]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Product_Material')
        ALTER TABLE [dbo].[Product] WITH CHECK ADD CONSTRAINT [FK_Product_Material] FOREIGN KEY ([MaterialId]) REFERENCES [dbo].[Material]([Id]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_BrandId' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
        CREATE NONCLUSTERED INDEX [IX_Products_BrandId] ON [dbo].[Product] ([BrandId]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_MaterialId' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
        CREATE NONCLUSTERED INDEX [IX_Products_MaterialId] ON [dbo].[Product] ([MaterialId]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_TargetGender' AND object_id = OBJECT_ID(N'[dbo].[Product]'))
        CREATE NONCLUSTERED INDEX [IX_Products_TargetGender] ON [dbo].[Product] ([TargetGender]);
END
GO

IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProductVariant_Size')
        ALTER TABLE [dbo].[ProductVariant] WITH CHECK ADD CONSTRAINT [FK_ProductVariant_Size] FOREIGN KEY ([SizeId]) REFERENCES [dbo].[Size]([Id]);
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ProductVariant_Color')
        ALTER TABLE [dbo].[ProductVariant] WITH CHECK ADD CONSTRAINT [FK_ProductVariant_Color] FOREIGN KEY ([ColorId]) REFERENCES [dbo].[Color]([Id]);
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ProductVariants_ProductId_SizeId_ColorId' AND object_id = OBJECT_ID(N'[dbo].[ProductVariant]'))
        CREATE NONCLUSTERED INDEX [IX_ProductVariants_ProductId_SizeId_ColorId] ON [dbo].[ProductVariant] ([ProductId], [SizeId], [ColorId]);
END
GO

IF OBJECT_ID(N'[dbo].[InventoryTransaction]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_InventoryTransaction_StockReceipt')
        ALTER TABLE [dbo].[InventoryTransaction] WITH CHECK ADD CONSTRAINT [FK_InventoryTransaction_StockReceipt] FOREIGN KEY ([StockReceiptId]) REFERENCES [dbo].[StockReceipt]([Id]);
END
GO

-- 4. Seed dữ liệu danh mục chuẩn thời trang nếu bảng mới đang trống
IF OBJECT_ID(N'[dbo].[Brand]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Brand])
BEGIN
    INSERT INTO [dbo].[Brand] ([BrandName], [Slug], [OriginCountry], [Description], [DisplayOrder], [IsActive], [CreatedDate])
    VALUES
        (N'Routine', N'routine', N'Việt Nam', N'Thời trang nam nữ phong cách tối giản, hiện đại', 1, 1, GETDATE()),
        (N'Coolmate', N'coolmate', N'Việt Nam', N'Thời trang cơ bản chất lượng cao dành cho nam giới', 2, 1, GETDATE()),
        (N'Uniqlo', N'uniqlo', N'Nhật Bản', N'Thời trang LifeWear tiện dụng, bền bỉ', 3, 1, GETDATE()),
        (N'Zara', N'zara', N'Tây Ban Nha', N'Thời trang xu hướng thanh lịch quốc tế', 4, 1, GETDATE()),
        (N'H&M', N'hm', N'Thụy Điển', N'Thời trang ứng dụng đa dạng phong cách', 5, 1, GETDATE());
END
GO

IF OBJECT_ID(N'[dbo].[Material]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Material])
BEGIN
    INSERT INTO [dbo].[Material] ([MaterialName], [Description], [IsActive], [CreatedDate])
    VALUES
        (N'Cotton 100%', N'Thoáng mát, thấm hút mồ hôi tốt', 1, GETDATE()),
        (N'Denim', N'Vải jean bền chắc, giữ form chuẩn', 1, GETDATE()),
        (N'Linen', N'Vải lanh tự nhiên, nhẹ mát mùa hè', 1, GETDATE()),
        (N'Kaki', N'Dày dặn, đứng form, ít nhăn', 1, GETDATE()),
        (N'Lụa / Polyester', N'Mềm mại, rủ dáng, dễ bảo quản', 1, GETDATE());
END
GO

IF OBJECT_ID(N'[dbo].[Size]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Size])
BEGIN
    INSERT INTO [dbo].[Size] ([SizeCode], [SizeName], [SizeGroup], [DisplayOrder], [IsActive])
    VALUES
        (N'XS', N'Size XS', N'Top', 1, 1),
        (N'S', N'Size S', N'Top', 2, 1),
        (N'M', N'Size M', N'Top', 3, 1),
        (N'L', N'Size L', N'Top', 4, 1),
        (N'XL', N'Size XL', N'Top', 5, 1),
        (N'2XL', N'Size 2XL', N'Top', 6, 1),
        (N'26', N'Size 26', N'Bottom', 11, 1),
        (N'28', N'Size 28', N'Bottom', 12, 1),
        (N'30', N'Size 30', N'Bottom', 13, 1),
        (N'32', N'Size 32', N'Bottom', 14, 1),
        (N'34', N'Size 34', N'Bottom', 15, 1),
        (N'36', N'Size 36', N'Bottom', 16, 1),
        (N'FreeSize', N'Free Size', N'FreeSize', 20, 1);
END
GO

IF OBJECT_ID(N'[dbo].[Color]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Color])
BEGIN
    INSERT INTO [dbo].[Color] ([ColorName], [HexCode], [DisplayOrder], [IsActive])
    VALUES
        (N'Trắng', N'#FFFFFF', 1, 1),
        (N'Đen', N'#111111', 2, 1),
        (N'Xanh', N'#1E5AA8', 3, 1),
        (N'Hồng', N'#E89EB8', 4, 1),
        (N'Be', N'#D8C7B2', 5, 1),
        (N'Xám', N'#808080', 6, 1),
        (N'Nâu', N'#6F4E37', 7, 1),
        (N'Đỏ Đô', N'#800020', 8, 1);
END
GO

IF OBJECT_ID(N'[dbo].[Supplier]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Supplier])
BEGIN
    INSERT INTO [dbo].[Supplier] ([SupplierCode], [SupplierName], [ContactName], [Phone], [Email], [Address], [IsActive], [CreatedDate])
    VALUES
        (N'NCC-001', N'Xưởng May Thời Trang Việt Tiến', N'Nguyễn Minh Tuấn', N'0903111222', N'sales@viettien-partner.vn', N'KCN Tân Bình, TP.HCM', 1, GETDATE()),
        (N'NCC-002', N'Công Ty Dệt May Gia Định', N'Trần Thị Lan', N'0908333444', N'supply@giadinh-textile.vn', N'Quận Bình Thạnh, TP.HCM', 1, GETDATE());
END
GO

-- 5. Ánh xạ tự động SizeId / ColorId cho ProductVariant cũ và đổ ProductImage từ Product
IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NOT NULL
BEGIN
    UPDATE pv
    SET pv.[SizeId] = s.[Id]
    FROM [dbo].[ProductVariant] pv
    INNER JOIN [dbo].[Size] s ON UPPER(LTRIM(RTRIM(pv.[Size]))) = UPPER(s.[SizeCode])
    WHERE pv.[SizeId] IS NULL AND pv.[Size] IS NOT NULL;

    UPDATE pv
    SET pv.[ColorId] = c.[Id]
    FROM [dbo].[ProductVariant] pv
    INNER JOIN [dbo].[Color] c ON LOWER(LTRIM(RTRIM(pv.[Color]))) = LOWER(c.[ColorName])
    WHERE pv.[ColorId] IS NULL AND pv.[Color] IS NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[ProductImage]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductImage])
BEGIN
    INSERT INTO [dbo].[ProductImage] ([ProductId], [ImageUrl], [AltText], [IsPrimary], [DisplayOrder], [CreatedDate])
    SELECT [Id], [ImageUrl], [ProductName], 1, 1, GETDATE()
    FROM [dbo].[Product]
    WHERE [ImageUrl] IS NOT NULL AND LTRIM(RTRIM([ImageUrl])) <> N'';

    INSERT INTO [dbo].[ProductImage] ([ProductId], [ImageUrl], [AltText], [IsPrimary], [DisplayOrder], [CreatedDate])
    SELECT [Id], [Detail1], [ProductName], 0, 2, GETDATE()
    FROM [dbo].[Product]
    WHERE [Detail1] IS NOT NULL AND LTRIM(RTRIM([Detail1])) <> N'';

    INSERT INTO [dbo].[ProductImage] ([ProductId], [ImageUrl], [AltText], [IsPrimary], [DisplayOrder], [CreatedDate])
    SELECT [Id], [Detail2], [ProductName], 0, 3, GETDATE()
    FROM [dbo].[Product]
    WHERE [Detail2] IS NOT NULL AND LTRIM(RTRIM([Detail2])) <> N'';
END
GO

-- 6. Filtered Unique Indexes & CHECK Constraints bảo vệ toàn vẹn dữ liệu
IF OBJECT_ID(N'[dbo].[Payment]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Payment_TransactionId' AND object_id = OBJECT_ID(N'[dbo].[Payment]'))
   AND NOT EXISTS (SELECT [TransactionId] FROM [dbo].[Payment] WHERE [TransactionId] IS NOT NULL GROUP BY [TransactionId] HAVING COUNT(*) > 1)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Payment_TransactionId]
    ON [dbo].[Payment] ([TransactionId])
    WHERE [TransactionId] IS NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_ProductVariant_Product_Size_Color' AND object_id = OBJECT_ID(N'[dbo].[ProductVariant]'))
   AND NOT EXISTS (SELECT [ProductId], [SizeId], [ColorId] FROM [dbo].[ProductVariant] WHERE [SizeId] IS NOT NULL AND [ColorId] IS NOT NULL GROUP BY [ProductId], [SizeId], [ColorId] HAVING COUNT(*) > 1)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_ProductVariant_Product_Size_Color]
    ON [dbo].[ProductVariant] ([ProductId], [SizeId], [ColorId])
    WHERE [SizeId] IS NOT NULL AND [ColorId] IS NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[CartItem]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CartItem_Cart_Product_Variant' AND object_id = OBJECT_ID(N'[dbo].[CartItem]'))
   AND NOT EXISTS (SELECT [CartId], [ProductId], [ProductVariantId] FROM [dbo].[CartItem] WHERE [ProductVariantId] IS NOT NULL GROUP BY [CartId], [ProductId], [ProductVariantId] HAVING COUNT(*) > 1)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_CartItem_Cart_Product_Variant]
    ON [dbo].[CartItem] ([CartId], [ProductId], [ProductVariantId])
    WHERE [ProductVariantId] IS NOT NULL;
END
GO

IF OBJECT_ID(N'[dbo].[CartItem]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_CartItem_Cart_Product_NoVariant' AND object_id = OBJECT_ID(N'[dbo].[CartItem]'))
   AND NOT EXISTS (SELECT [CartId], [ProductId] FROM [dbo].[CartItem] WHERE [ProductVariantId] IS NULL GROUP BY [CartId], [ProductId] HAVING COUNT(*) > 1)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_CartItem_Cart_Product_NoVariant]
    ON [dbo].[CartItem] ([CartId], [ProductId])
    WHERE [ProductVariantId] IS NULL;
END
GO

IF OBJECT_ID(N'[dbo].[Product]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Product_Price')
        ALTER TABLE [dbo].[Product] WITH NOCHECK ADD CONSTRAINT [CK_Product_Price] CHECK ([Price] >= 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Product_Stock')
        ALTER TABLE [dbo].[Product] WITH NOCHECK ADD CONSTRAINT [CK_Product_Stock] CHECK ([Stock] >= 0);
END
GO

IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ProductVariant_Stock')
BEGIN
    ALTER TABLE [dbo].[ProductVariant] WITH NOCHECK ADD CONSTRAINT [CK_ProductVariant_Stock] CHECK ([Stock] >= 0);
END
GO

IF OBJECT_ID(N'[dbo].[OrderDetail]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_OrderDetail_Quantity')
BEGIN
    ALTER TABLE [dbo].[OrderDetail] WITH NOCHECK ADD CONSTRAINT [CK_OrderDetail_Quantity] CHECK ([Quantity] > 0);
END
GO

IF OBJECT_ID(N'[dbo].[ProductReview]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_ProductReview_Rating')
BEGIN
    ALTER TABLE [dbo].[ProductReview] WITH NOCHECK ADD CONSTRAINT [CK_ProductReview_Rating] CHECK ([Rating] BETWEEN 1 AND 5);
END
GO

IF OBJECT_ID(N'[dbo].[Coupon]', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Coupon_Dates')
BEGIN
    ALTER TABLE [dbo].[Coupon] WITH NOCHECK ADD CONSTRAINT [CK_Coupon_Dates] CHECK ([EndDate] > [StartDate]);
END
GO
GO

-- ===== MIGRATION 004 =====
-- Migration 004: Seed dữ liệu mặc định cho Permission, RolePermission, Collection, Address
-- Script idempotent (an toàn chạy lại nhiều lần, bảo toàn dữ liệu hiện có)

-- 1. Seed các quyền mặc định nếu chưa có
IF OBJECT_ID(N'[dbo].[Permission]', N'U') IS NOT NULL
BEGIN
    DECLARE @Perms TABLE ([Name] NVARCHAR(100), [Description] NVARCHAR(200), [Module] NVARCHAR(100), [Action] NVARCHAR(50));
    INSERT INTO @Perms ([Name], [Description], [Module], [Action]) VALUES
        (N'Product.View', N'Xem danh sách sản phẩm', N'Product', N'View'),
        (N'Product.Create', N'Thêm mới sản phẩm', N'Product', N'Create'),
        (N'Product.Edit', N'Chỉnh sửa sản phẩm', N'Product', N'Edit'),
        (N'Product.Delete', N'Xóa sản phẩm', N'Product', N'Delete'),
        (N'Catalog.Manage', N'Quản lý danh mục, thương hiệu, thuộc tính, bộ sưu tập', N'Catalog', N'Edit'),
        (N'Inventory.Manage', N'Quản lý kho, nhà cung cấp và phiếu nhập kho', N'Inventory', N'Approve'),
        (N'Order.View', N'Xem đơn hàng', N'Order', N'View'),
        (N'Order.Update', N'Cập nhật trạng thái đơn hàng & vận đơn', N'Order', N'Edit'),
        (N'Return.Manage', N'Xử lý đổi/trả hàng và hoàn tiền', N'Return', N'Refund'),
        (N'Promotion.Manage', N'Quản lý khuyến mãi & mã giảm giá', N'Promotion', N'Edit'),
        (N'User.Manage', N'Quản lý tài khoản người dùng', N'User', N'Edit'),
        (N'Review.Manage', N'Kiểm duyệt đánh giá và bình luận', N'Review', N'Approve'),
        (N'AuditLog.View', N'Xem nhật ký thao tác hệ thống', N'Report', N'View'),
        (N'Permission.Manage', N'Quản lý vai trò và phân quyền', N'Permission', N'Approve');

    INSERT INTO [dbo].[Permission] ([Name], [Description], [Module], [Action], [CreatedDate])
    SELECT p.[Name], p.[Description], p.[Module], p.[Action], GETDATE()
    FROM @Perms p
    WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Permission] ex WHERE ex.[Name] = p.[Name]);
END
GO

-- 2. Gán đủ quyền mặc định cho Role Admin
IF OBJECT_ID(N'[dbo].[RolePermission]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[dbo].[Role]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[dbo].[Permission]', N'U') IS NOT NULL
BEGIN
    DECLARE @AdminRoleId INT = (SELECT TOP 1 [Id] FROM [dbo].[Role] WHERE [RoleName] = N'Admin');
    IF @AdminRoleId IS NOT NULL
    BEGIN
        INSERT INTO [dbo].[RolePermission] ([RoleId], [PermissionId], [CreatedDate])
        SELECT @AdminRoleId, p.[Id], GETDATE()
        FROM [dbo].[Permission] p
        WHERE NOT EXISTS (
            SELECT 1 FROM [dbo].[RolePermission] rp
            WHERE rp.[RoleId] = @AdminRoleId AND rp.[PermissionId] = p.[Id]
        );
    END
END
GO

-- 3. Seed 2 bộ sưu tập mẫu nếu bảng Collection đang trống
IF OBJECT_ID(N'[dbo].[Collection]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Collection])
BEGIN
    INSERT INTO [dbo].[Collection] ([Name], [Description], [ImageUrl], [Slug], [DisplayOrder], [IsActive], [CreatedDate])
    VALUES
        (N'Bộ Sưu Tập Xuân - Hè 2026', N'Thiết kế thoáng nhẹ, chất liệu cotton và lanh cho ngày nắng', N'/Image/ao10.jpg', N'bo-suu-tap-xuan-he-2026', 1, 1, GETDATE()),
        (N'Minimalist Office Essentials', N'Phong cách công sở tối giản, lịch sự và dễ phối đồ', N'/Image/ao12.jpg', N'minimalist-office-essentials', 2, 1, GETDATE());
END
GO
GO

-- ===== MIGRATION 005 =====
-- Migration 005: Nạp & chuẩn hóa bộ 20 sản phẩm thực từ server cũ (http://fashionstore999.somee.com)
-- kết hợp danh mục, thương hiệu, chất liệu, size, màu sắc, biến thể, thư viện ảnh và bộ sưu tập.
-- Script hoàn toàn idempotent (chỉ thêm phần còn thiếu, không ghi đè hoặc mất dữ liệu hiện có).

-- 1. Đảm bảo Role chuẩn
IF OBJECT_ID(N'[dbo].[Role]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Role] WHERE [RoleName] = N'Admin')
        INSERT INTO [dbo].[Role] ([RoleName], [Description]) VALUES (N'Admin', N'Quản trị viên');
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Role] WHERE [RoleName] = N'User')
        INSERT INTO [dbo].[Role] ([RoleName], [Description]) VALUES (N'User', N'Người dùng');
END
GO

-- 2. Đảm bảo tài khoản admin & testuser nếu bảng User đang trống
IF OBJECT_ID(N'[dbo].[User]', N'U') IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[User])
BEGIN
    DECLARE @AdminRoleId INT = (SELECT TOP 1 [Id] FROM [dbo].[Role] WHERE [RoleName] = N'Admin');
    DECLARE @UserRoleId INT = (SELECT TOP 1 [Id] FROM [dbo].[Role] WHERE [RoleName] = N'User');

    IF @AdminRoleId IS NOT NULL
        INSERT INTO [dbo].[User] ([Username], [Email], [PasswordHash], [FullName], [Phone], [RoleId], [CreatedDate], [IsActive], [TotalOrderValue], [TotalOrders])
        VALUES (N'admin', N'admin@fashionstore.com', N'$2a$11$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy', N'Administrator', N'0123456789', @AdminRoleId, GETDATE(), 1, 0, 0);

    IF @UserRoleId IS NOT NULL
        INSERT INTO [dbo].[User] ([Username], [Email], [PasswordHash], [FullName], [Phone], [RoleId], [CreatedDate], [IsActive], [TotalOrderValue], [TotalOrders])
        VALUES (N'testuser', N'test@fashionstore.com', N'$2a$11$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy', N'Test User', N'0987654321', @UserRoleId, GETDATE(), 1, 0, 0);
END
GO

-- 3. Đảm bảo 7 Category cha - con chuẩn
IF OBJECT_ID(N'[dbo].[Category]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Category] WHERE [Slug] = N'ao' OR [CategoryName] = N'Áo Thời Trang')
        INSERT INTO [dbo].[Category] ([CategoryName], [Description], [Slug], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Áo Thời Trang', N'Các dòng áo sơ mi, áo thun, áo khoác', N'ao', 1, 1, GETDATE());

    IF NOT EXISTS (SELECT 1 FROM [dbo].[Category] WHERE [Slug] = N'quan' OR [CategoryName] = N'Quần Thời Trang')
        INSERT INTO [dbo].[Category] ([CategoryName], [Description], [Slug], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Quần Thời Trang', N'Các dòng quần jean, quần tây, quần short', N'quan', 2, 1, GETDATE());

    IF NOT EXISTS (SELECT 1 FROM [dbo].[Category] WHERE [Slug] = N'vay' OR [CategoryName] IN (N'Váy', N'Váy & Đầm'))
        INSERT INTO [dbo].[Category] ([CategoryName], [Description], [Slug], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Váy & Đầm', N'Váy đầm, chân váy nữ', N'vay', 3, 1, GETDATE());

    DECLARE @ParentAo INT = (SELECT TOP 1 [Id] FROM [dbo].[Category] WHERE [Slug] = N'ao' OR [CategoryName] = N'Áo Thời Trang');
    DECLARE @ParentQuan INT = (SELECT TOP 1 [Id] FROM [dbo].[Category] WHERE [Slug] = N'quan' OR [CategoryName] = N'Quần Thời Trang');

    IF NOT EXISTS (SELECT 1 FROM [dbo].[Category] WHERE [Slug] = N'ao-nam' OR [CategoryName] = N'Áo Nam')
        INSERT INTO [dbo].[Category] ([CategoryName], [Description], [Slug], [ParentCategoryId], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Áo Nam', N'Áo sơ mi, áo thun, áo khoác nam', N'ao-nam', @ParentAo, 4, 1, GETDATE());

    IF NOT EXISTS (SELECT 1 FROM [dbo].[Category] WHERE [Slug] = N'ao-nu' OR [CategoryName] = N'Áo Nữ')
        INSERT INTO [dbo].[Category] ([CategoryName], [Description], [Slug], [ParentCategoryId], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Áo Nữ', N'Áo kiểu, áo len, áo khoác nữ', N'ao-nu', @ParentAo, 5, 1, GETDATE());

    IF NOT EXISTS (SELECT 1 FROM [dbo].[Category] WHERE [Slug] = N'quan-nam' OR [CategoryName] = N'Quần Nam')
        INSERT INTO [dbo].[Category] ([CategoryName], [Description], [Slug], [ParentCategoryId], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Quần Nam', N'Quần jean, quần tây, quần short nam', N'quan-nam', @ParentQuan, 6, 1, GETDATE());

    IF NOT EXISTS (SELECT 1 FROM [dbo].[Category] WHERE [Slug] = N'quan-nu' OR [CategoryName] = N'Quần Nữ')
        INSERT INTO [dbo].[Category] ([CategoryName], [Description], [Slug], [ParentCategoryId], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Quần Nữ', N'Quần jean, quần short nữ', N'quan-nu', @ParentQuan, 7, 1, GETDATE());
END
GO

-- 4. Seed 20 sản phẩm chuẩn từ server cũ + ảnh cục bộ nếu chưa tồn tại theo SKU
IF OBJECT_ID(N'[dbo].[Product]', N'U') IS NOT NULL
BEGIN
    DECLARE @CatAoNam INT = (SELECT TOP 1 [Id] FROM [dbo].[Category] WHERE [Slug] = N'ao-nam' OR [CategoryName] = N'Áo Nam');
    DECLARE @CatAoNu INT = (SELECT TOP 1 [Id] FROM [dbo].[Category] WHERE [Slug] = N'ao-nu' OR [CategoryName] = N'Áo Nữ');
    DECLARE @CatQuanNam INT = (SELECT TOP 1 [Id] FROM [dbo].[Category] WHERE [Slug] = N'quan-nam' OR [CategoryName] = N'Quần Nam');
    DECLARE @CatQuanNu INT = (SELECT TOP 1 [Id] FROM [dbo].[Category] WHERE [Slug] = N'quan-nu' OR [CategoryName] = N'Quần Nữ');
    DECLARE @CatVay INT = (SELECT TOP 1 [Id] FROM [dbo].[Category] WHERE [Slug] = N'vay' OR [CategoryName] IN (N'Váy', N'Váy & Đầm'));

    DECLARE @B_Routine INT = (SELECT TOP 1 [Id] FROM [dbo].[Brand] WHERE [BrandName] = N'Routine');
    DECLARE @B_Coolmate INT = (SELECT TOP 1 [Id] FROM [dbo].[Brand] WHERE [BrandName] = N'Coolmate');
    DECLARE @B_Uniqlo INT = (SELECT TOP 1 [Id] FROM [dbo].[Brand] WHERE [BrandName] = N'Uniqlo');
    DECLARE @B_Zara INT = (SELECT TOP 1 [Id] FROM [dbo].[Brand] WHERE [BrandName] = N'Zara');
    DECLARE @B_HM INT = (SELECT TOP 1 [Id] FROM [dbo].[Brand] WHERE [BrandName] = N'H&M');

    DECLARE @M_Cotton INT = (SELECT TOP 1 [Id] FROM [dbo].[Material] WHERE [MaterialName] LIKE N'Cotton%');
    DECLARE @M_Denim INT = (SELECT TOP 1 [Id] FROM [dbo].[Material] WHERE [MaterialName] = N'Denim');
    DECLARE @M_Linen INT = (SELECT TOP 1 [Id] FROM [dbo].[Material] WHERE [MaterialName] = N'Linen');
    DECLARE @M_Kaki INT = (SELECT TOP 1 [Id] FROM [dbo].[Material] WHERE [MaterialName] = N'Kaki');
    DECLARE @M_Lua INT = (SELECT TOP 1 [Id] FROM [dbo].[Material] WHERE [MaterialName] LIKE N'Lụa%');

    DECLARE @ProductsSeed TABLE (
        [SKU] NVARCHAR(50),
        [Slug] NVARCHAR(200),
        [ProductName] NVARCHAR(200),
        [Description] NVARCHAR(MAX),
        [Price] DECIMAL(18, 2),
        [DiscountPrice] DECIMAL(18, 2),
        [CostPrice] DECIMAL(18, 2),
        [CategoryId] INT,
        [BrandId] INT,
        [MaterialId] INT,
        [TargetGender] NVARCHAR(30),
        [Season] NVARCHAR(50),
        [ImageUrl] NVARCHAR(255),
        [Detail1] NVARCHAR(255),
        [Detail2] NVARCHAR(255),
        [Stock] INT,
        [Featured] BIT
    );

    INSERT INTO @ProductsSeed VALUES
        (N'AO-NAM-001', N'ao-khoac-bomber-varsity-xanh-reu', N'Áo Khoác Bomber/Varsity Phối Màu Xanh Rêu Kem', N'Áo khoác kiểu Bomber/Varsity cá tính với thân áo màu xanh rêu đậm và tay áo màu kem. Thiết kế cổ bẻ trắng, có viền sọc ở gấu áo và chi tiết thêu số "25". Phù hợp phong cách thể thao, năng động.', 299000, 249000, 150000, @CatAoNam, @B_Routine, @M_Cotton, N'Nam', N'Thu-Đông', N'/Image/ao10.jpg', N'/Image/ao10_detail1.jpg', N'/Image/ao10_detail2.jpg', 151, 1),
        (N'AO-NU-001', N'ao-dai-nu-co-tron', N'Áo Dài Nữ Cổ Tròn', N'Áo dài nữ basic, form dáng mềm mại, chất liệu cotton thoáng mát dễ phối đồ trong nhiều dịp.', 199000, 159000, 100000, @CatAoNu, @B_Uniqlo, @M_Cotton, N'Nữ', N'Quanh năm', N'/Image/ao11.jpg', N'/Image/ao11_detail1.jpg', N'/Image/ao11_detail2.jpg', 120, 1),
        (N'AO-NU-002', N'ao-len-dai-tay-trang-stillness', N'Áo Len Dài Tay Trắng In Chữ "STILLNESS"', N'Áo len mỏng dài tay màu trắng kem, cổ tròn, với chi tiết in chữ "STILLNESS" và sọc ngang màu đỏ. Thiết kế đơn giản, năng động, dễ phối cùng quần jeans.', 259000, 159000, 110000, @CatAoNu, @B_Zara, @M_Cotton, N'Nữ', N'Thu-Đông', N'/Image/ao12.jpg', N'/Image/ao12_detail1.jpg', N'/Image/ao12_detail2.jpg', 61, 1),
        (N'AO-NU-003', N'ao-cardigan-crop-top-soc-ngang', N'Áo Cardigan Crop Top Sọc Ngang Hải Quân', N'Áo cardigan mỏng dáng lửng (crop top) họa tiết sọc ngang trắng kem và xanh navy. Thiết kế cổ tròn cài cúc sang trọng, phù hợp phong cách thanh lịch.', 549000, 449000, 270000, @CatAoNu, @B_HM, @M_Cotton, N'Nữ', N'Thu-Đông', N'/Image/ao13.jpg', N'/Image/ao13_detail1.jpg', N'/Image/ao13_detail2.jpg', 102, 1),
        (N'AO-NU-004', N'ao-khoac-du-da-ngoai-co-mu', N'Áo Khoác Dù Dã Ngoại Có Mũ Màu Trắng Kem', N'Áo khoác ngoài nhẹ kiểu dáng thể thao, có mũ và khóa zip cài phía trước, bo chun nhẹ ở cổ tay và gấu áo. Thích hợp chống nắng, chắn gió nhẹ.', 299000, 259000, 150000, @CatAoNu, @B_Uniqlo, @M_Lua, N'Unisex', N'Quanh năm', N'/Image/ao14.jpg', N'/Image/ao14_detail1.jpg', N'/Image/ao14_detail2.jpg', 96, 1),
        (N'QUAN-NAM-001', N'quan-short-the-thao-be-xam', N'Quần Short Thể Thao Màu Be/Xám Nhạt', N'Quần short nỉ/thun thể thao ngang đùi màu be nhạt, phù hợp cho hoạt động thể thao hoặc phong cách athleisure thoải mái.', 150000, NULL, 80000, @CatQuanNam, @B_Coolmate, @M_Cotton, N'Nam', N'Xuân-Hè', N'/Image/quan6.jpg', N'/Image/quan6_detail1.jpg', N'/Image/quan6_detail2.jpg', 45, 0),
        (N'QUAN-NAM-002', N'quan-short-denim-den-mickey', N'Quần Short Denim Đen Rửa Trôi Thêu Hình Mickey', N'Quần short denim dáng suông màu đen wash xám, ống rộng ngang gối, phong cách đường phố trẻ trung.', 159000, NULL, 85000, @CatQuanNam, @B_Routine, @M_Denim, N'Unisex', N'Xuân-Hè', N'/Image/quan10.jpg', N'/Image/quan10_detail1.jpg', N'/Image/quan10_detail2.jpg', 110, 1),
        (N'VAY-001', N'chan-vay-mini-xoe-tang-xanh-pastel', N'Chân Váy Mini Xòe Tầng Dệt Kim Màu Xanh Pastel', N'Chân váy mini dáng xòe xếp tầng bèo nhún điệu đà, chất liệu dệt kim mỏng nhẹ màu xanh pastel ngọt ngào.', 150000, 129000, 75000, @CatVay, @B_Zara, @M_Lua, N'Nữ', N'Xuân-Hè', N'/Image/quan18.jpg', N'/Image/quan18_detail1.jpg', N'/Image/quan18_detail2.jpg', 36, 1),
        (N'VAY-002', N'chan-vay-mini-chu-a-hoa-nhi', N'Chân Váy Mini Chữ A Họa Tiết Hoa Nhí Viền Bèo', N'Chân váy mini dáng chữ A màu kem in họa tiết hoa nhí, viền bèo mỏng ở gấu váy, mang phong cách nữ tính mùa xuân hè.', 399000, 299000, 180000, @CatVay, @B_HM, @M_Linen, N'Nữ', N'Xuân-Hè', N'/Image/quan20.jpg', N'/Image/quan20_detail1.jpg', N'/Image/quan20_detail2.jpg', 42, 1),
        (N'QUAN-NU-001', N'quan-short-jeans-nu-ca-tinh', N'Quần Short Jeans Nữ Cạp Vừa Cá Tính', N'Quần short jeans cạp vừa tôn dáng, chất liệu denim bền đẹp dễ phối cùng áo thun hoặc áo kiểu.', 159000, NULL, 85000, @CatQuanNu, @B_Zara, @M_Denim, N'Nữ', N'Quanh năm', N'/Image/quan11.jpg', N'/Image/quan11_detail1.jpg', N'/Image/quan11_detail2.jpg', 48, 1),
        (N'QUAN-NAM-003', N'quan-short-kaki-nau-dat', N'Quần Short Kaki Màu Nâu Đất Cơ Bản', N'Quần short kaki trơn màu nâu đất/oliu kiểu dáng ống đứng cơ bản, dễ phối sơ mi hoặc áo thun khi đi chơi, du lịch.', 99000, NULL, 55000, @CatQuanNam, @B_Coolmate, @M_Kaki, N'Nam', N'Xuân-Hè', N'/Image/quan7.jpg', N'/Image/quan7_detail1.jpg', N'/Image/quan7_detail2.jpg', 60, 0),
        (N'QUAN-NAM-004', N'quan-jogger-ni-kem-soc-xanh', N'Quần Jogger Nỉ Màu Kem Sọc Xanh Đậm', N'Quần jogger nỉ màu kem nhạt phối sọc dọc xanh đậm bên hông, bo chun cổ chân năng động.', 299000, 249000, 145000, @CatQuanNam, @B_Routine, @M_Cotton, N'Unisex', N'Thu-Đông', N'/Image/quan8.jpg', N'/Image/quan8_detail1.jpg', N'/Image/quan8_detail2.jpg', 150, 0),
        (N'AO-NU-005', N'so-mi-sat-nach-soc-xanh-nhat', N'Sơ Mi Sát Nách Cầu Vai Ráp Sọc Nhỏ Xanh Nhạt', N'Áo sơ mi cộc tay thiết kế cầu vai cách điệu độ phồng nhẹ, họa tiết sọc nhỏ xanh nhạt trên nền trắng thanh lịch.', 199000, 159000, 95000, @CatAoNu, @B_Zara, @M_Linen, N'Nữ', N'Xuân-Hè', N'/Image/ao19.jpg', N'/Image/ao19_detail1.jpg', N'/Image/ao19_detail2.jpg', 45, 0),
        (N'AO-NAM-002', N'ao-polo-len-det-kim-soc-ngang', N'Áo Polo Len Dệt Kim Sọc Ngang Đen Trắng', N'Áo polo ngắn tay dệt kim họa tiết sọc ngang đen trắng nổi bật, thiết kế cổ bẻ cài cúc lịch lãm và thoải mái.', 399000, 299000, 175000, @CatAoNam, @B_Routine, @M_Cotton, N'Nam', N'Quanh năm', N'/Image/ao8.jpg', N'/Image/ao8_detail1.jpg', N'/Image/ao8_detail2.jpg', 60, 0),
        (N'AO-NAM-003', N'ao-khoac-jacket-texture-ke-soc', N'Áo Khoác Jacket Texture Kẻ Sọc Đen Trắng', N'Áo khoác jacket form rộng chất liệu dệt texture kẻ sọc đen trắng xám, thiết kế túi hộp tiện dụng chuẩn streetwear.', 499000, 399000, 230000, @CatAoNam, @B_Coolmate, @M_Kaki, N'Nam', N'Thu-Đông', N'/Image/ao7.jpg', N'/Image/ao7_detail1.jpg', N'/Image/ao7_detail2.jpg', 150, 1),
        (N'AO-NAM-004', N'ao-khoac-jean-nam-wash-xanh', N'Áo Khoác Jean Nam Wash Xanh Cổ Điển', N'Áo khoác denim nam wash xanh đứng form, đường chỉ nổi chắc chắn, dễ kết hợp áo thun basic.', 459000, 389000, 220000, @CatAoNam, @B_Routine, @M_Denim, N'Nam', N'Quanh năm', N'/Image/ao6.jpg', N'/Image/ao6_detail1.jpg', N'/Image/ao6_detail2.jpg', 55, 1),
        (N'AO-NAM-005', N'ao-so-mi-oxford-nam-dai-tay', N'Áo Sơ Mi Oxford Nam Dài Tay Thanh Lịch', N'Áo sơ mi vải Oxford cotton mềm mịn, giữ form tốt, phù hợp môi trường công sở và gặp gỡ đối tác.', 349000, 299000, 165000, @CatAoNam, @B_Uniqlo, @M_Cotton, N'Nam', N'Quanh năm', N'/Image/ao9.jpg', N'/Image/ao9_detail1.jpg', N'/Image/ao9_detail2.jpg', 72, 0),
        (N'AO-NU-006', N'ao-kieu-nu-tay-bong-co-vuong', N'Áo Kiểu Nữ Tay Bồng Cổ Vuông Mùa Hè', N'Áo kiểu nữ cổ vuông tôn dáng, chất vải lanh thoáng nhẹ thích hợp dạo phố và du lịch.', 279000, 229000, 130000, @CatAoNu, @B_HM, @M_Linen, N'Nữ', N'Xuân-Hè', N'/Image/ao15.jpg', N'/Image/ao15_detail1.jpg', N'/Image/ao15_detail2.jpg', 64, 1),
        (N'QUAN-NU-002', N'quan-jeans-nu-ong-suong-cap-cao', N'Quần Jeans Nữ Ống Suông Cạp Cao Tôn Dáng', N'Quần jeans nữ cạp cao ống suông hack dáng, chất denim co giãn nhẹ thoải mái cả ngày.', 499000, 429000, 240000, @CatQuanNu, @B_Zara, @M_Denim, N'Nữ', N'Quanh năm', N'/Image/quan12.jpg', N'/Image/quan12_detail1.jpg', N'/Image/quan12_detail2.jpg', 52, 1),
        (N'QUAN-NAM-005', N'quan-tay-nam-ong-dung-cong-so', N'Quần Tây Nam Ống Đứng Công Sở Tối Giản', N'Quần tây nam dáng suông đứng ít nhăn, đường ly sắc nét phù hợp mặc đi làm hoặc dự tiệc.', 429000, 369000, 205000, @CatQuanNam, @B_Routine, @M_Kaki, N'Nam', N'Quanh năm', N'/Image/quan14.jpg', N'/Image/quan14_detail1.jpg', N'/Image/quan14_detail2.jpg', 68, 0);

    INSERT INTO [dbo].[Product]
        ([ProductName], [Description], [Price], [DiscountPrice], [CostPrice], [CategoryId], [BrandId], [MaterialId], [TargetGender], [Season], [Slug], [SKU], [ImageUrl], [Detail1], [Detail2], [Stock], [LowStockThreshold], [Featured], [IsActive], [CreatedDate])
    SELECT
        s.[ProductName], s.[Description], s.[Price], s.[DiscountPrice], s.[CostPrice], s.[CategoryId], s.[BrandId], s.[MaterialId], s.[TargetGender], s.[Season], s.[Slug], s.[SKU], s.[ImageUrl], s.[Detail1], s.[Detail2], s.[Stock], 10, s.[Featured], 1, GETDATE()
    FROM @ProductsSeed s
    WHERE NOT EXISTS (
        SELECT 1 FROM [dbo].[Product] p WHERE p.[SKU] = s.[SKU] OR p.[Slug] = s.[Slug]
    );
END
GO

-- 5. Đảm bảo ProductImage có đủ ảnh chính + Detail1 + Detail2 cho từng sản phẩm
IF OBJECT_ID(N'[dbo].[ProductImage]', N'U') IS NOT NULL
BEGIN
    INSERT INTO [dbo].[ProductImage] ([ProductId], [ImageUrl], [AltText], [IsPrimary], [DisplayOrder], [CreatedDate])
    SELECT p.[Id], p.[ImageUrl], p.[ProductName], 1, 1, GETDATE()
    FROM [dbo].[Product] p
    WHERE p.[ImageUrl] IS NOT NULL AND LTRIM(RTRIM(p.[ImageUrl])) <> N''
      AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductImage] pi WHERE pi.[ProductId] = p.[Id] AND pi.[ImageUrl] = p.[ImageUrl]);

    INSERT INTO [dbo].[ProductImage] ([ProductId], [ImageUrl], [AltText], [IsPrimary], [DisplayOrder], [CreatedDate])
    SELECT p.[Id], p.[Detail1], p.[ProductName], 0, 2, GETDATE()
    FROM [dbo].[Product] p
    WHERE p.[Detail1] IS NOT NULL AND LTRIM(RTRIM(p.[Detail1])) <> N''
      AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductImage] pi WHERE pi.[ProductId] = p.[Id] AND pi.[ImageUrl] = p.[Detail1]);

    INSERT INTO [dbo].[ProductImage] ([ProductId], [ImageUrl], [AltText], [IsPrimary], [DisplayOrder], [CreatedDate])
    SELECT p.[Id], p.[Detail2], p.[ProductName], 0, 3, GETDATE()
    FROM [dbo].[Product] p
    WHERE p.[Detail2] IS NOT NULL AND LTRIM(RTRIM(p.[Detail2])) <> N''
      AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductImage] pi WHERE pi.[ProductId] = p.[Id] AND pi.[ImageUrl] = p.[Detail2]);
END
GO

-- 6. Tự động sinh biến thể SizeId + ColorId chuẩn cho những sản phẩm chưa có ProductVariant
IF OBJECT_ID(N'[dbo].[ProductVariant]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[dbo].[Size]', N'U') IS NOT NULL
   AND OBJECT_ID(N'[dbo].[Color]', N'U') IS NOT NULL
BEGIN
    -- Nhóm Áo & Váy -> Size Top (S, M, L) x Màu (Trắng, Đen)
    INSERT INTO [dbo].[ProductVariant] ([ProductId], [SizeId], [ColorId], [Size], [Color], [SKU], [Price], [Stock], [ImageUrl], [IsActive], [CreatedDate])
    SELECT
        p.[Id],
        s.[Id],
        c.[Id],
        s.[SizeCode],
        c.[ColorName],
        ISNULL(p.[SKU], N'SP-' + CAST(p.[Id] AS NVARCHAR(10))) + N'-' + s.[SizeCode] + N'-' + CAST(c.[Id] AS NVARCHAR(5)),
        NULL,
        12,
        p.[ImageUrl],
        1,
        GETDATE()
    FROM [dbo].[Product] p
    INNER JOIN [dbo].[Category] cat ON p.[CategoryId] = cat.[Id]
    INNER JOIN [dbo].[Size] s ON s.[SizeGroup] = N'Top' AND s.[SizeCode] IN (N'S', N'M', N'L')
    INNER JOIN [dbo].[Color] c ON c.[ColorName] IN (N'Trắng', N'Đen')
    WHERE ISNULL(cat.[Slug], N'') NOT LIKE N'quan%'
      AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductVariant] pv WHERE pv.[ProductId] = p.[Id]);

    -- Nhóm Quần -> Size Bottom (28, 30, 32) x Màu (Đen, Xanh)
    INSERT INTO [dbo].[ProductVariant] ([ProductId], [SizeId], [ColorId], [Size], [Color], [SKU], [Price], [Stock], [ImageUrl], [IsActive], [CreatedDate])
    SELECT
        p.[Id],
        s.[Id],
        c.[Id],
        s.[SizeCode],
        c.[ColorName],
        ISNULL(p.[SKU], N'SP-' + CAST(p.[Id] AS NVARCHAR(10))) + N'-' + s.[SizeCode] + N'-' + CAST(c.[Id] AS NVARCHAR(5)),
        NULL,
        10,
        p.[ImageUrl],
        1,
        GETDATE()
    FROM [dbo].[Product] p
    INNER JOIN [dbo].[Category] cat ON p.[CategoryId] = cat.[Id]
    INNER JOIN [dbo].[Size] s ON s.[SizeGroup] = N'Bottom' AND s.[SizeCode] IN (N'28', N'30', N'32')
    INNER JOIN [dbo].[Color] c ON c.[ColorName] IN (N'Đen', N'Xanh')
    WHERE ISNULL(cat.[Slug], N'') LIKE N'quan%'
      AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductVariant] pv WHERE pv.[ProductId] = p.[Id]);
END
GO

-- 7. Đảm bảo đủ 3 Collection mẫu và gắn ProductCollection
IF OBJECT_ID(N'[dbo].[Collection]', N'U') IS NOT NULL AND OBJECT_ID(N'[dbo].[ProductCollection]', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM [dbo].[Collection] WHERE [Slug] = N'streetwear-nang-dong')
        INSERT INTO [dbo].[Collection] ([Name], [Description], [ImageUrl], [Slug], [DisplayOrder], [IsActive], [CreatedDate])
        VALUES (N'Streetwear & Năng Động', N'Phong cách đường phố cá tính với bomber, denim wash và jogger', N'/Image/ao7.jpg', N'streetwear-nang-dong', 3, 1, GETDATE());

    DECLARE @ColSummer INT = (SELECT TOP 1 [Id] FROM [dbo].[Collection] WHERE [Slug] = N'bo-suu-tap-xuan-he-2026');
    DECLARE @ColOffice INT = (SELECT TOP 1 [Id] FROM [dbo].[Collection] WHERE [Slug] = N'minimalist-office-essentials');
    DECLARE @ColStreet INT = (SELECT TOP 1 [Id] FROM [dbo].[Collection] WHERE [Slug] = N'streetwear-nang-dong');

    IF @ColSummer IS NOT NULL
        INSERT INTO [dbo].[ProductCollection] ([ProductId], [CollectionId], [DisplayOrder], [CreatedDate])
        SELECT p.[Id], @ColSummer, 1, GETDATE()
        FROM [dbo].[Product] p
        WHERE p.[Season] = N'Xuân-Hè'
          AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductCollection] pc WHERE pc.[CollectionId] = @ColSummer AND pc.[ProductId] = p.[Id]);

    IF @ColOffice IS NOT NULL
        INSERT INTO [dbo].[ProductCollection] ([ProductId], [CollectionId], [DisplayOrder], [CreatedDate])
        SELECT p.[Id], @ColOffice, 1, GETDATE()
        FROM [dbo].[Product] p
        WHERE p.[SKU] IN (N'AO-NAM-002', N'AO-NAM-005', N'AO-NU-003', N'QUAN-NAM-005')
          AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductCollection] pc WHERE pc.[CollectionId] = @ColOffice AND pc.[ProductId] = p.[Id]);

    IF @ColStreet IS NOT NULL
        INSERT INTO [dbo].[ProductCollection] ([ProductId], [CollectionId], [DisplayOrder], [CreatedDate])
        SELECT p.[Id], @ColStreet, 1, GETDATE()
        FROM [dbo].[Product] p
        WHERE p.[SKU] IN (N'AO-NAM-001', N'AO-NAM-003', N'AO-NAM-004', N'QUAN-NAM-002', N'QUAN-NAM-004')
          AND NOT EXISTS (SELECT 1 FROM [dbo].[ProductCollection] pc WHERE pc.[CollectionId] = @ColStreet AND pc.[ProductId] = p.[Id]);
END
GO
GO
