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
