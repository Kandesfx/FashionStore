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
