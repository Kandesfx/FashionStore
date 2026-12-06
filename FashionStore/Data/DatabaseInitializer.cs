using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using FashionStore.Models.Entities;

namespace FashionStore.Data
{
    public class DatabaseInitializer : CreateDatabaseIfNotExists<ApplicationDbContext>
    {
        protected override void Seed(ApplicationDbContext context)
        {
            // 1. Seed Roles
            var adminRole = new Role { RoleName = "Admin", Description = "Quản trị viên" };
            var userRole = new Role { RoleName = "User", Description = "Người dùng" };
            context.Roles.Add(adminRole);
            context.Roles.Add(userRole);
            context.SaveChanges();

            // 2. Seed Users
            var adminUser = new User
            {
                Username = "admin",
                Email = "admin@fashionstore.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                FullName = "Administrator",
                Phone = "0123456789",
                RoleId = adminRole.Id,
                CreatedDate = DateTime.Now,
                IsActive = true
            };
            var testUser = new User
            {
                Username = "testuser",
                Email = "test@fashionstore.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Test@123"),
                FullName = "Test User",
                Phone = "0987654321",
                RoleId = userRole.Id,
                CreatedDate = DateTime.Now,
                IsActive = true
            };
            context.Users.Add(adminUser);
            context.Users.Add(testUser);
            context.SaveChanges();

            // 3. Seed Brands, Materials, Sizes, Colors, Suppliers
            var brands = new[]
            {
                new Brand { BrandName = "Routine", Slug = "routine", OriginCountry = "Việt Nam", Description = "Thời trang tối giản, hiện đại", DisplayOrder = 1, IsActive = true, CreatedDate = DateTime.Now },
                new Brand { BrandName = "Coolmate", Slug = "coolmate", OriginCountry = "Việt Nam", Description = "Thời trang cơ bản chất lượng cao", DisplayOrder = 2, IsActive = true, CreatedDate = DateTime.Now },
                new Brand { BrandName = "Uniqlo", Slug = "uniqlo", OriginCountry = "Nhật Bản", Description = "Thời trang LifeWear tiện dụng", DisplayOrder = 3, IsActive = true, CreatedDate = DateTime.Now },
                new Brand { BrandName = "Zara", Slug = "zara", OriginCountry = "Tây Ban Nha", Description = "Thời trang thanh lịch quốc tế", DisplayOrder = 4, IsActive = true, CreatedDate = DateTime.Now },
                new Brand { BrandName = "H&M", Slug = "hm", OriginCountry = "Thụy Điển", Description = "Thời trang ứng dụng đa dạng", DisplayOrder = 5, IsActive = true, CreatedDate = DateTime.Now }
            };
            context.Brands.AddRange(brands);
            context.SaveChanges();

            var materials = new[]
            {
                new Material { MaterialName = "Cotton 100%", Description = "Thoáng mát, thấm hút mồ hôi tốt", IsActive = true, CreatedDate = DateTime.Now },
                new Material { MaterialName = "Denim", Description = "Vải jean bền chắc, giữ form chuẩn", IsActive = true, CreatedDate = DateTime.Now },
                new Material { MaterialName = "Linen", Description = "Vải lanh tự nhiên, nhẹ mát", IsActive = true, CreatedDate = DateTime.Now },
                new Material { MaterialName = "Kaki", Description = "Dày dặn, đứng form, ít nhăn", IsActive = true, CreatedDate = DateTime.Now },
                new Material { MaterialName = "Lụa / Polyester", Description = "Mềm mại, rủ dáng", IsActive = true, CreatedDate = DateTime.Now }
            };
            context.Materials.AddRange(materials);
            context.SaveChanges();

            var sizes = new[]
            {
                new Size { SizeCode = "XS", SizeName = "Size XS", SizeGroup = "Top", DisplayOrder = 1, IsActive = true },
                new Size { SizeCode = "S", SizeName = "Size S", SizeGroup = "Top", DisplayOrder = 2, IsActive = true },
                new Size { SizeCode = "M", SizeName = "Size M", SizeGroup = "Top", DisplayOrder = 3, IsActive = true },
                new Size { SizeCode = "L", SizeName = "Size L", SizeGroup = "Top", DisplayOrder = 4, IsActive = true },
                new Size { SizeCode = "XL", SizeName = "Size XL", SizeGroup = "Top", DisplayOrder = 5, IsActive = true },
                new Size { SizeCode = "2XL", SizeName = "Size 2XL", SizeGroup = "Top", DisplayOrder = 6, IsActive = true },
                new Size { SizeCode = "26", SizeName = "Size 26", SizeGroup = "Bottom", DisplayOrder = 11, IsActive = true },
                new Size { SizeCode = "28", SizeName = "Size 28", SizeGroup = "Bottom", DisplayOrder = 12, IsActive = true },
                new Size { SizeCode = "30", SizeName = "Size 30", SizeGroup = "Bottom", DisplayOrder = 13, IsActive = true },
                new Size { SizeCode = "32", SizeName = "Size 32", SizeGroup = "Bottom", DisplayOrder = 14, IsActive = true },
                new Size { SizeCode = "34", SizeName = "Size 34", SizeGroup = "Bottom", DisplayOrder = 15, IsActive = true },
                new Size { SizeCode = "36", SizeName = "Size 36", SizeGroup = "Bottom", DisplayOrder = 16, IsActive = true },
                new Size { SizeCode = "FreeSize", SizeName = "Free Size", SizeGroup = "FreeSize", DisplayOrder = 20, IsActive = true }
            };
            context.Sizes.AddRange(sizes);
            context.SaveChanges();

            var colors = new[]
            {
                new Color { ColorName = "Trắng", HexCode = "#FFFFFF", DisplayOrder = 1, IsActive = true },
                new Color { ColorName = "Đen", HexCode = "#111111", DisplayOrder = 2, IsActive = true },
                new Color { ColorName = "Xanh", HexCode = "#1E5AA8", DisplayOrder = 3, IsActive = true },
                new Color { ColorName = "Hồng", HexCode = "#E89EB8", DisplayOrder = 4, IsActive = true },
                new Color { ColorName = "Be", HexCode = "#D8C7B2", DisplayOrder = 5, IsActive = true },
                new Color { ColorName = "Xám", HexCode = "#808080", DisplayOrder = 6, IsActive = true },
                new Color { ColorName = "Nâu", HexCode = "#6F4E37", DisplayOrder = 7, IsActive = true },
                new Color { ColorName = "Đỏ Đô", HexCode = "#800020", DisplayOrder = 8, IsActive = true }
            };
            context.Colors.AddRange(colors);
            context.SaveChanges();

            var suppliers = new[]
            {
                new Supplier { SupplierCode = "NCC-001", SupplierName = "Xưởng May Thời Trang Việt Tiến", ContactName = "Nguyễn Minh Tuấn", Phone = "0903111222", Email = "sales@viettien-partner.vn", Address = "KCN Tân Bình, TP.HCM", IsActive = true, CreatedDate = DateTime.Now },
                new Supplier { SupplierCode = "NCC-002", SupplierName = "Công Ty Dệt May Gia Định", ContactName = "Trần Thị Lan", Phone = "0908333444", Email = "supply@giadinh-textile.vn", Address = "Quận Bình Thạnh, TP.HCM", IsActive = true, CreatedDate = DateTime.Now }
            };
            context.Suppliers.AddRange(suppliers);
            context.SaveChanges();

            // 4. Seed Categories phân cấp cha - con
            var catAo = new Category { CategoryName = "Áo Thời Trang", Description = "Các dòng áo sơ mi, áo thun, áo khoác", Slug = "ao", DisplayOrder = 1, IsActive = true, CreatedDate = DateTime.Now };
            var catQuan = new Category { CategoryName = "Quần Thời Trang", Description = "Các dòng quần jean, quần tây, quần short", Slug = "quan", DisplayOrder = 2, IsActive = true, CreatedDate = DateTime.Now };
            var catVay = new Category { CategoryName = "Váy & Đầm", Description = "Váy đầm, chân váy nữ", Slug = "vay", DisplayOrder = 3, IsActive = true, CreatedDate = DateTime.Now };
            context.Categories.AddRange(new[] { catAo, catQuan, catVay });
            context.SaveChanges();

            var catAoNam = new Category { CategoryName = "Áo Nam", Description = "Áo sơ mi, áo thun nam", Slug = "ao-nam", ParentCategoryId = catAo.Id, DisplayOrder = 4, IsActive = true, CreatedDate = DateTime.Now };
            var catAoNu = new Category { CategoryName = "Áo Nữ", Description = "Áo sơ mi, áo thun nữ", Slug = "ao-nu", ParentCategoryId = catAo.Id, DisplayOrder = 5, IsActive = true, CreatedDate = DateTime.Now };
            var catQuanNam = new Category { CategoryName = "Quần Nam", Description = "Quần jean, quần tây nam", Slug = "quan-nam", ParentCategoryId = catQuan.Id, DisplayOrder = 6, IsActive = true, CreatedDate = DateTime.Now };
            var catQuanNu = new Category { CategoryName = "Quần Nữ", Description = "Quần jean, quần short nữ", Slug = "quan-nu", ParentCategoryId = catQuan.Id, DisplayOrder = 7, IsActive = true, CreatedDate = DateTime.Now };
            context.Categories.AddRange(new[] { catAoNam, catAoNu, catQuanNam, catQuanNu });
            context.SaveChanges();

            var sizeMap = sizes.ToDictionary(s => $"{s.SizeGroup}:{s.SizeCode}", s => s.Id, StringComparer.OrdinalIgnoreCase);
            var colorMap = colors.ToDictionary(c => c.ColorName, c => c.Id, StringComparer.OrdinalIgnoreCase);

            // 5. Seed Products (gắn đầy đủ Brand, Material, TargetGender, Season, CostPrice)
            var p1 = new Product
            {
                ProductName = "Áo Sơ Mi Nam Trắng",
                Description = "Áo sơ mi nam form rộng, chất liệu cotton cao cấp, thoáng mát, dễ mặc",
                Price = 299000,
                DiscountPrice = 249000,
                CostPrice = 150000,
                CategoryId = catAoNam.Id,
                BrandId = brands[0].Id,
                MaterialId = materials[0].Id,
                TargetGender = "Nam",
                Season = "Quanh năm",
                Slug = "ao-so-mi-nam-trang",
                SKU = "AO-NAM-001",
                ImageUrl = "/Image/ao10.jpg",
                Detail1 = "/Image/ao10_detail1.jpg",
                Detail2 = "/Image/ao10_detail2.jpg",
                Stock = 50,
                Featured = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            var p2 = new Product
            {
                ProductName = "Áo Thun Nữ Cổ Tròn",
                Description = "Áo thun nữ basic, nhiều màu sắc, chất liệu cotton mềm mại",
                Price = 199000,
                DiscountPrice = 149000,
                CostPrice = 90000,
                CategoryId = catAoNu.Id,
                BrandId = brands[2].Id,
                MaterialId = materials[0].Id,
                TargetGender = "Nữ",
                Season = "Xuân-Hè",
                Slug = "ao-thun-nu-co-tron",
                SKU = "AO-NU-001",
                ImageUrl = "/Image/ao11.jpg",
                Detail1 = "/Image/ao11_detail1.jpg",
                Detail2 = "/Image/ao11_detail2.jpg",
                Stock = 100,
                Featured = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            var p3 = new Product
            {
                ProductName = "Quần Jean Nam",
                Description = "Quần jean nam form slim, chất liệu denim cao cấp, bền đẹp",
                Price = 599000,
                CostPrice = 320000,
                CategoryId = catQuanNam.Id,
                BrandId = brands[1].Id,
                MaterialId = materials[1].Id,
                TargetGender = "Nam",
                Season = "Quanh năm",
                Slug = "quan-jean-nam",
                SKU = "QUAN-NAM-001",
                ImageUrl = "/Image/ao12.jpg",
                Detail1 = "/Image/ao12_detail1.jpg",
                Detail2 = "/Image/ao12_detail2.jpg",
                Stock = 30,
                Featured = false,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            var p4 = new Product
            {
                ProductName = "Quần Jean Nữ",
                Description = "Quần jean nữ form skinny, tôn dáng, nhiều size",
                Price = 549000,
                DiscountPrice = 449000,
                CostPrice = 270000,
                CategoryId = catQuanNu.Id,
                BrandId = brands[3].Id,
                MaterialId = materials[1].Id,
                TargetGender = "Nữ",
                Season = "Quanh năm",
                Slug = "quan-jean-nu",
                SKU = "QUAN-NU-001",
                ImageUrl = "/Image/ao13.jpg",
                Detail1 = "/Image/ao13_detail1.jpg",
                Detail2 = "/Image/ao13_detail2.jpg",
                Stock = 40,
                Featured = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            var p5 = new Product
            {
                ProductName = "Váy Đầm Dạo Phố",
                Description = "Váy đầm nữ dạo phố, thiết kế trẻ trung, năng động",
                Price = 399000,
                CostPrice = 200000,
                CategoryId = catVay.Id,
                BrandId = brands[4].Id,
                MaterialId = materials[4].Id,
                TargetGender = "Nữ",
                Season = "Xuân-Hè",
                Slug = "vay-dam-dao-pho",
                SKU = "VAY-001",
                ImageUrl = "/Image/ao14.jpg",
                Detail1 = "/Image/ao14_detail1.jpg",
                Detail2 = "/Image/ao14_detail2.jpg",
                Stock = 25,
                Featured = true,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            var products = new[] { p1, p2, p3, p4, p5 };
            context.Products.AddRange(products);
            context.SaveChanges();

            // 6. Seed ProductImages từ ảnh sản phẩm
            var productImages = new List<ProductImage>();
            foreach (var prod in products)
            {
                if (!string.IsNullOrWhiteSpace(prod.ImageUrl))
                    productImages.Add(new ProductImage { ProductId = prod.Id, ImageUrl = prod.ImageUrl, AltText = prod.ProductName, IsPrimary = true, DisplayOrder = 1, CreatedDate = DateTime.Now });
                if (!string.IsNullOrWhiteSpace(prod.Detail1))
                    productImages.Add(new ProductImage { ProductId = prod.Id, ImageUrl = prod.Detail1, AltText = prod.ProductName, IsPrimary = false, DisplayOrder = 2, CreatedDate = DateTime.Now });
                if (!string.IsNullOrWhiteSpace(prod.Detail2))
                    productImages.Add(new ProductImage { ProductId = prod.Id, ImageUrl = prod.Detail2, AltText = prod.ProductName, IsPrimary = false, DisplayOrder = 3, CreatedDate = DateTime.Now });
            }
            context.ProductImages.AddRange(productImages);
            context.SaveChanges();

            // 7. Seed ProductVariants gắn SizeId và ColorId chuẩn
            var productVariants = new List<ProductVariant>();
            foreach (var size in new[] { "S", "M", "L", "XL" })
            {
                foreach (var color in new[] { "Trắng", "Xanh", "Đen" })
                {
                    productVariants.Add(new ProductVariant
                    {
                        ProductId = p1.Id,
                        SizeId = sizeMap[$"Top:{size}"],
                        ColorId = colorMap[color],
                        Size = size,
                        Color = color,
                        SKU = $"AO-NAM-001-{size}-{color.Substring(0, 2).ToUpper()}",
                        Price = color == "Trắng" ? (decimal?)249000 : (color == "Xanh" ? (decimal?)259000 : (decimal?)269000),
                        Stock = size == "M" ? 20 : (size == "L" ? 15 : 10),
                        ImageUrl = color == "Trắng" ? "/Image/ao10.jpg" : (color == "Xanh" ? "/Image/ao10_blue.jpg" : "/Image/ao10_black.jpg"),
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            foreach (var size in new[] { "XS", "S", "M", "L" })
            {
                foreach (var color in new[] { "Hồng", "Trắng", "Đen", "Xanh" })
                {
                    productVariants.Add(new ProductVariant
                    {
                        ProductId = p2.Id,
                        SizeId = sizeMap[$"Top:{size}"],
                        ColorId = colorMap[color],
                        Size = size,
                        Color = color,
                        SKU = $"AO-NU-001-{size}-{color.Substring(0, 2).ToUpper()}",
                        Price = null,
                        Stock = size == "M" ? 25 : (size == "L" ? 20 : 15),
                        ImageUrl = $"/Image/ao11_{color.ToLower()}.jpg",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            foreach (var size in new[] { "28", "30", "32", "34", "36" })
            {
                foreach (var color in new[] { "Xanh", "Đen" })
                {
                    productVariants.Add(new ProductVariant
                    {
                        ProductId = p3.Id,
                        SizeId = sizeMap[$"Bottom:{size}"],
                        ColorId = colorMap[color],
                        Size = size,
                        Color = color,
                        SKU = $"QUAN-NAM-001-{size}-{color.Substring(0, 2).ToUpper()}",
                        Price = null,
                        Stock = (size == "30" || size == "32") ? 8 : 5,
                        ImageUrl = color == "Xanh" ? "/Image/ao12.jpg" : "/Image/ao12_black.jpg",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            foreach (var size in new[] { "26", "28", "30", "32" })
            {
                foreach (var color in new[] { "Xanh", "Đen", "Trắng" })
                {
                    productVariants.Add(new ProductVariant
                    {
                        ProductId = p4.Id,
                        SizeId = sizeMap[$"Bottom:{size}"],
                        ColorId = colorMap[color],
                        Size = size,
                        Color = color,
                        SKU = $"QUAN-NU-001-{size}-{color.Substring(0, 2).ToUpper()}",
                        Price = null,
                        Stock = (size == "28" || size == "30") ? 10 : 7,
                        ImageUrl = color == "Xanh" ? "/Image/ao13.jpg" : (color == "Đen" ? "/Image/ao13_black.jpg" : "/Image/ao13_white.jpg"),
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            foreach (var size in new[] { "S", "M", "L", "XL" })
            {
                foreach (var color in new[] { "Hồng", "Xanh", "Trắng", "Đen" })
                {
                    productVariants.Add(new ProductVariant
                    {
                        ProductId = p5.Id,
                        SizeId = sizeMap[$"Top:{size}"],
                        ColorId = colorMap[color],
                        Size = size,
                        Color = color,
                        SKU = $"VAY-001-{size}-{color.Substring(0, 2).ToUpper()}",
                        Price = null,
                        Stock = size == "M" ? 8 : (size == "L" ? 6 : 5),
                        ImageUrl = $"/Image/ao14_{color.ToLower()}.jpg",
                        IsActive = true,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            context.ProductVariants.AddRange(productVariants);
            context.SaveChanges();

            // Đồng bộ tổng Product.Stock = tổng tồn kho biến thể
            foreach (var prod in products)
            {
                prod.Stock = productVariants.Where(v => v.ProductId == prod.Id).Sum(v => v.Stock);
                prod.UpdatedDate = DateTime.Now;
            }
            context.SaveChanges();

            // 8. Seed Collection mẫu
            var summerCollection = new Collection
            {
                Name = "Bộ Sưu Tập Xuân Hè",
                Slug = "xuan-he",
                Description = "Các thiết kế tối giản, thoáng mát cho ngày nắng",
                DisplayOrder = 1,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Collections.Add(summerCollection);
            context.SaveChanges();

            context.ProductCollections.AddRange(new[]
            {
                new ProductCollection { ProductId = p1.Id, CollectionId = summerCollection.Id, DisplayOrder = 1 },
                new ProductCollection { ProductId = p2.Id, CollectionId = summerCollection.Id, DisplayOrder = 2 },
                new ProductCollection { ProductId = p5.Id, CollectionId = summerCollection.Id, DisplayOrder = 3 }
            });
            context.SaveChanges();

            // 9. Seed Phiếu nhập kho & Giao dịch tồn kho đầu kỳ
            var firstVariantProd1 = productVariants.First(v => v.ProductId == p1.Id);
            var firstVariantProd2 = productVariants.First(v => v.ProductId == p2.Id);

            var receipt = new StockReceipt
            {
                ReceiptCode = "PN-0001",
                SupplierId = suppliers[0].Id,
                ReceivedByUserId = adminUser.Id,
                ReceiptDate = DateTime.Now.AddDays(-10),
                TotalAmount = 30 * 150000m + 20 * 90000m,
                Status = "Completed",
                Notes = "Nhập kho đầu kỳ",
                CreatedDate = DateTime.Now.AddDays(-10)
            };
            context.StockReceipts.Add(receipt);
            context.SaveChanges();

            context.StockReceiptDetails.AddRange(new[]
            {
                new StockReceiptDetail { StockReceiptId = receipt.Id, ProductId = p1.Id, ProductVariantId = firstVariantProd1.Id, Quantity = 30, UnitCost = 150000m, SubTotal = 30 * 150000m },
                new StockReceiptDetail { StockReceiptId = receipt.Id, ProductId = p2.Id, ProductVariantId = firstVariantProd2.Id, Quantity = 20, UnitCost = 90000m, SubTotal = 20 * 90000m }
            });

            context.InventoryTransactions.AddRange(new[]
            {
                new InventoryTransaction { ProductId = p1.Id, ProductVariantId = firstVariantProd1.Id, StockReceiptId = receipt.Id, UnitCost = 150000m, TransactionType = "Import", Quantity = 30, Notes = "Nhập kho đầu kỳ - áo sơ mi", CreatedByUserId = adminUser.Id, CreatedDate = DateTime.Now.AddDays(-10) },
                new InventoryTransaction { ProductId = p1.Id, ProductVariantId = firstVariantProd1.Id, UnitCost = 150000m, TransactionType = "Sale", Quantity = 5, Notes = "Bán hàng", CreatedDate = DateTime.Now.AddDays(-3) },
                new InventoryTransaction { ProductId = p2.Id, ProductVariantId = firstVariantProd2.Id, StockReceiptId = receipt.Id, UnitCost = 90000m, TransactionType = "Import", Quantity = 20, Notes = "Nhập kho đầu kỳ - áo thun", CreatedByUserId = adminUser.Id, CreatedDate = DateTime.Now.AddDays(-8) },
                new InventoryTransaction { ProductId = p2.Id, ProductVariantId = firstVariantProd2.Id, UnitCost = 90000m, TransactionType = "Adjustment_Increase", Quantity = 5, Notes = "Kiểm kê tăng thêm", CreatedByUserId = adminUser.Id, CreatedDate = DateTime.Now.AddDays(-2) }
            });
            context.SaveChanges();

            // 10. Seed Permissions & RolePermissions
            var permissions = new[]
            {
                new Permission { Name = "Product.View", Description = "Xem sản phẩm", Module = "Product", Action = "View", CreatedDate = DateTime.Now },
                new Permission { Name = "Product.Create", Description = "Tạo sản phẩm", Module = "Product", Action = "Create", CreatedDate = DateTime.Now },
                new Permission { Name = "Product.Edit", Description = "Sửa sản phẩm", Module = "Product", Action = "Edit", CreatedDate = DateTime.Now },
                new Permission { Name = "Product.Delete", Description = "Xóa sản phẩm", Module = "Product", Action = "Delete", CreatedDate = DateTime.Now },
                new Permission { Name = "Order.View", Description = "Xem đơn hàng", Module = "Order", Action = "View", CreatedDate = DateTime.Now },
                new Permission { Name = "Order.Edit", Description = "Sửa đơn hàng", Module = "Order", Action = "Edit", CreatedDate = DateTime.Now },
                new Permission { Name = "Review.Manage", Description = "Quản lý đánh giá", Module = "Review", Action = "Manage", CreatedDate = DateTime.Now },
                new Permission { Name = "Review.Approve", Description = "Duyệt đánh giá", Module = "Review", Action = "Approve", CreatedDate = DateTime.Now },
                new Permission { Name = "Review.Delete", Description = "Xóa đánh giá", Module = "Review", Action = "Delete", CreatedDate = DateTime.Now }
            };
            context.Permissions.AddRange(permissions);
            context.SaveChanges();

            foreach (var permission in permissions)
            {
                context.RolePermissions.Add(new RolePermission
                {
                    RoleId = adminRole.Id,
                    PermissionId = permission.Id,
                    CreatedDate = DateTime.Now
                });
            }
            context.SaveChanges();

            // 11. Seed Reviews & Comments
            var sampleReviews = new[]
            {
                new ProductReview
                {
                    ProductId = p1.Id,
                    UserId = testUser.Id,
                    Rating = 5,
                    Title = "Sản phẩm tuyệt vời!",
                    ReviewText = "Áo sơ mi này rất đẹp, chất liệu tốt, mặc rất thoải mái. Đáng giá tiền!",
                    Status = "Approved",
                    IsVerifiedPurchase = true,
                    CreatedDate = DateTime.Now.AddDays(-5)
                },
                new ProductReview
                {
                    ProductId = p1.Id,
                    UserId = adminUser.Id,
                    Rating = 4,
                    Title = "Khá ổn",
                    ReviewText = "Chất lượng tốt nhưng giá hơi cao một chút.",
                    Status = "Approved",
                    IsVerifiedPurchase = false,
                    CreatedDate = DateTime.Now.AddDays(-3)
                },
                new ProductReview
                {
                    ProductId = p2.Id,
                    UserId = testUser.Id,
                    Rating = 5,
                    Title = "Rất hài lòng",
                    ReviewText = "Áo thun mặc rất mát, form đẹp, nhiều màu để chọn.",
                    Status = "Approved",
                    IsVerifiedPurchase = true,
                    CreatedDate = DateTime.Now.AddDays(-2)
                }
            };
            context.ProductReviews.AddRange(sampleReviews);
            context.SaveChanges();

            context.ReviewComments.Add(new ReviewComment
            {
                ProductReviewId = sampleReviews[0].Id,
                UserId = adminUser.Id,
                CommentText = "Cảm ơn bạn đã đánh giá! Chúng tôi sẽ tiếp tục cải thiện chất lượng sản phẩm.",
                Status = "Approved",
                IsAdminReply = true,
                CreatedDate = DateTime.Now.AddDays(-4)
            });
            context.SaveChanges();

            // 12. Seed Coupons & Promotions (+ PromotionTargets)
            var coupons = new[]
            {
                new Coupon
                {
                    Code = "WELCOME10",
                    Name = "Giảm 10% đơn đầu",
                    Description = "Giảm 10% cho đơn hàng đầu tiên, tối đa 50k",
                    DiscountType = "Percentage",
                    DiscountPercentage = 10,
                    MaximumDiscountAmount = 50000,
                    MinimumOrderAmount = 200000,
                    StartDate = DateTime.Now.AddDays(-10),
                    EndDate = DateTime.Now.AddDays(30),
                    UsageLimit = 100,
                    UsageLimitPerUser = 1,
                    IsActive = true,
                    CreatedDate = DateTime.Now
                },
                new Coupon
                {
                    Code = "FIX50K",
                    Name = "Giảm 50k",
                    Description = "Giảm trực tiếp 50k cho đơn từ 400k",
                    DiscountType = "FixedAmount",
                    DiscountAmount = 50000,
                    MinimumOrderAmount = 400000,
                    StartDate = DateTime.Now.AddDays(-5),
                    EndDate = DateTime.Now.AddDays(20),
                    UsageLimit = 200,
                    UsageLimitPerUser = 2,
                    IsActive = true,
                    CreatedDate = DateTime.Now
                }
            };
            context.Coupons.AddRange(coupons);

            var promo1 = new Promotion
            {
                Name = "Summer Sale 15%",
                Description = "Giảm 15% cho đơn từ 500k",
                PromotionType = "Percentage",
                DiscountPercentage = 15,
                MinimumOrderAmount = 500000,
                MaximumDiscountAmount = 80000,
                StartDate = DateTime.Now.AddDays(-7),
                EndDate = DateTime.Now.AddDays(14),
                UsageLimit = 300,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            var promo2 = new Promotion
            {
                Name = "Freeship 30k",
                Description = "Miễn phí vận chuyển tối đa 30k cho đơn từ 300k",
                PromotionType = "FreeShipping",
                DiscountAmount = 30000,
                MinimumOrderAmount = 300000,
                StartDate = DateTime.Now.AddDays(-3),
                EndDate = DateTime.Now.AddDays(10),
                UsageLimit = 500,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Promotions.AddRange(new[] { promo1, promo2 });
            context.SaveChanges();

            context.PromotionTargets.AddRange(new[]
            {
                new PromotionTarget { PromotionId = promo1.Id, TargetType = "Category", TargetId = catAo.Id },
                new PromotionTarget { PromotionId = promo2.Id, TargetType = "All", TargetId = null }
            });
            context.SaveChanges();

            // 13. Seed Orders, OrderDetails (kèm Variant + CostPrice), CouponUsage & Wishlist
            var order1 = new Order
            {
                UserId = testUser.Id,
                OrderDate = DateTime.Now.AddDays(-2),
                TotalAmount = 677000,
                Status = "Delivered",
                ShippingAddress = "123 Đường A, Quận 1, TP.HCM",
                PaymentMethod = "COD",
                Notes = "Giao giờ hành chính",
                RecipientPhone = "0987654321",
                RecipientName = "Test User",
                ShippingFee = 30000,
                DiscountAmount = 50000,
                CouponCode = "FIX50K",
                CompletedDate = DateTime.Now.AddDays(-1)
            };
            var order2 = new Order
            {
                UserId = adminUser.Id,
                OrderDate = DateTime.Now.AddDays(-1),
                TotalAmount = 569000,
                Status = "Pending",
                ShippingAddress = "456 Đường B, Quận 3, TP.HCM",
                PaymentMethod = "SePay",
                Notes = "Liên hệ trước khi giao",
                RecipientPhone = "0123456789",
                RecipientName = "Administrator",
                ShippingFee = 0,
                DiscountAmount = 30000,
                CouponCode = "WELCOME10"
            };
            context.Orders.AddRange(new[] { order1, order2 });
            context.SaveChanges();

            var p3Variant = productVariants.First(v => v.ProductId == p3.Id);
            context.OrderDetails.AddRange(new[]
            {
                new OrderDetail { OrderId = order1.Id, ProductId = p1.Id, ProductVariantId = firstVariantProd1.Id, Size = firstVariantProd1.Size, Color = firstVariantProd1.Color, Quantity = 2, UnitPrice = 249000, SubTotal = 498000, CostPrice = p1.CostPrice },
                new OrderDetail { OrderId = order1.Id, ProductId = p2.Id, ProductVariantId = firstVariantProd2.Id, Size = firstVariantProd2.Size, Color = firstVariantProd2.Color, Quantity = 1, UnitPrice = 199000, SubTotal = 199000, CostPrice = p2.CostPrice },
                new OrderDetail { OrderId = order2.Id, ProductId = p3.Id, ProductVariantId = p3Variant.Id, Size = p3Variant.Size, Color = p3Variant.Color, Quantity = 1, UnitPrice = 599000, SubTotal = 599000, CostPrice = p3.CostPrice }
            });

            context.CouponUsages.AddRange(new[]
            {
                new CouponUsage { CouponId = coupons[1].Id, OrderId = order1.Id, UserId = testUser.Id, DiscountAmount = 50000, UsedDate = DateTime.Now.AddDays(-2) },
                new CouponUsage { CouponId = coupons[0].Id, OrderId = order2.Id, UserId = adminUser.Id, DiscountAmount = 30000, UsedDate = DateTime.Now.AddDays(-1) }
            });

            context.Wishlists.Add(new Wishlist
            {
                UserId = testUser.Id,
                ProductId = p4.Id,
                CreatedDate = DateTime.Now
            });

            // 14. Seed Addresses, Collections, Shipments, Permissions & RolePermissions
            context.Addresses.Add(new Address
            {
                UserId = testUser.Id,
                RecipientName = "Test User",
                Phone = "0987654321",
                StreetAddress = "123 Đường Lê Lợi",
                Ward = "Phường Bến Nghé",
                District = "Quận 1",
                Province = "TP.HCM",
                AddressType = "Home",
                IsDefault = true,
                CreatedDate = DateTime.Now
            });

            var colSummer = new Collection
            {
                Name = "Bộ Sưu Tập Xuân - Hè 2026",
                Description = "Thiết kế thoáng nhẹ, chất liệu cotton và lanh cho ngày nắng",
                ImageUrl = "/Image/ao10.jpg",
                Slug = "bo-suu-tap-xuan-he-2026",
                DisplayOrder = 1,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            var colEssential = new Collection
            {
                Name = "Minimalist Office Essentials",
                Description = "Phong cách công sở tối giản, lịch sự và dễ phối đồ",
                ImageUrl = "/Image/ao12.jpg",
                Slug = "minimalist-office-essentials",
                DisplayOrder = 2,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Collections.AddRange(new[] { colSummer, colEssential });
            context.SaveChanges();

            context.ProductCollections.AddRange(new[]
            {
                new ProductCollection { CollectionId = colSummer.Id, ProductId = p2.Id, DisplayOrder = 1, CreatedDate = DateTime.Now },
                new ProductCollection { CollectionId = colSummer.Id, ProductId = p5.Id, DisplayOrder = 2, CreatedDate = DateTime.Now },
                new ProductCollection { CollectionId = colEssential.Id, ProductId = p1.Id, DisplayOrder = 1, CreatedDate = DateTime.Now },
                new ProductCollection { CollectionId = colEssential.Id, ProductId = p3.Id, DisplayOrder = 2, CreatedDate = DateTime.Now },
                new ProductCollection { CollectionId = colEssential.Id, ProductId = p4.Id, DisplayOrder = 3, CreatedDate = DateTime.Now }
            });

            context.Shipments.Add(new Shipment
            {
                OrderId = order1.Id,
                ShippingCompany = "Giao Hàng Nhanh (GHN)",
                TrackingNumber = "GHN-SEED-1001",
                Status = "Delivered",
                ShippingFee = 30000,
                ShippingAddress = order1.ShippingAddress,
                RecipientName = order1.RecipientName,
                RecipientPhone = order1.RecipientPhone,
                PackedDate = DateTime.Now.AddDays(-2),
                ShippedDate = DateTime.Now.AddDays(-1).AddHours(-12),
                DeliveredDate = DateTime.Now.AddDays(-1),
                CreatedDate = DateTime.Now.AddDays(-2)
            });

            var defaultPerms = new[]
            {
                new Permission { Name = "Product.View", Description = "Xem danh sách sản phẩm", Module = "Product", Action = "View", CreatedDate = DateTime.Now },
                new Permission { Name = "Product.Create", Description = "Thêm mới sản phẩm", Module = "Product", Action = "Create", CreatedDate = DateTime.Now },
                new Permission { Name = "Product.Edit", Description = "Chỉnh sửa sản phẩm", Module = "Product", Action = "Edit", CreatedDate = DateTime.Now },
                new Permission { Name = "Product.Delete", Description = "Xóa sản phẩm", Module = "Product", Action = "Delete", CreatedDate = DateTime.Now },
                new Permission { Name = "Catalog.Manage", Description = "Quản lý danh mục, thương hiệu, thuộc tính, bộ sưu tập", Module = "Catalog", Action = "Edit", CreatedDate = DateTime.Now },
                new Permission { Name = "Inventory.Manage", Description = "Quản lý kho, nhà cung cấp và phiếu nhập kho", Module = "Inventory", Action = "Approve", CreatedDate = DateTime.Now },
                new Permission { Name = "Order.View", Description = "Xem đơn hàng", Module = "Order", Action = "View", CreatedDate = DateTime.Now },
                new Permission { Name = "Order.Update", Description = "Cập nhật trạng thái đơn hàng & vận đơn", Module = "Order", Action = "Edit", CreatedDate = DateTime.Now },
                new Permission { Name = "Return.Manage", Description = "Xử lý đổi/trả hàng và hoàn tiền", Module = "Return", Action = "Refund", CreatedDate = DateTime.Now },
                new Permission { Name = "Promotion.Manage", Description = "Quản lý khuyến mãi & mã giảm giá", Module = "Promotion", Action = "Edit", CreatedDate = DateTime.Now },
                new Permission { Name = "User.Manage", Description = "Quản lý tài khoản người dùng", Module = "User", Action = "Edit", CreatedDate = DateTime.Now },
                new Permission { Name = "Review.Manage", Description = "Kiểm duyệt đánh giá và bình luận", Module = "Review", Action = "Approve", CreatedDate = DateTime.Now },
                new Permission { Name = "AuditLog.View", Description = "Xem nhật ký thao tác hệ thống", Module = "Report", Action = "View", CreatedDate = DateTime.Now },
                new Permission { Name = "Permission.Manage", Description = "Quản lý vai trò và phân quyền", Module = "Permission", Action = "Approve", CreatedDate = DateTime.Now }
            };
            context.Permissions.AddRange(defaultPerms);
            context.SaveChanges();

            foreach (var perm in defaultPerms)
            {
                context.RolePermissions.Add(new RolePermission
                {
                    RoleId = adminRole.Id,
                    PermissionId = perm.Id,
                    CreatedDate = DateTime.Now
                });
            }
            context.SaveChanges();

            base.Seed(context);
        }
    }
}
