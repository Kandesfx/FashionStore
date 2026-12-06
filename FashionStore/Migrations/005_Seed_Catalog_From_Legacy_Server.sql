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
        VALUES (N'admin', N'admin@fashionstore.com', N'$2a$11$xuvSGosl06IyJTRqKb367Oa6rcD5KSiSZM3QTLDz6UjlNaF95KTIa', N'Administrator', N'0123456789', @AdminRoleId, GETDATE(), 1, 0, 0);

    IF @UserRoleId IS NOT NULL
        INSERT INTO [dbo].[User] ([Username], [Email], [PasswordHash], [FullName], [Phone], [RoleId], [CreatedDate], [IsActive], [TotalOrderValue], [TotalOrders])
        VALUES (N'testuser', N'test@fashionstore.com', N'$2a$11$R6DVuClyNv4r5q6upXiZ5.2sVAKyoHsya4DWTuoKFM8zzru4zCbvG', N'Test User', N'0987654321', @UserRoleId, GETDATE(), 1, 0, 0);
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
