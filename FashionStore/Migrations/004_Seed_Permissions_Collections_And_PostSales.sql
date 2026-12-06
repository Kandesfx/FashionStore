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
