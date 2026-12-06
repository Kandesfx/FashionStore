# HƯỚNG DẪN TRÌNH BÀY BÁO CÁO & ĐỐI CHIẾU CHẤM ĐIỂM ĐỒ ÁN MÔN HỌC LẬP TRÌNH WEB (HUIT)

**Đề tài:** Website Thương mại Điện tử & Quản lý Cửa hàng Thời trang (**FashionStore**)  
**Học phần:** Lập trình Web (Mã HP: `0101002921` — Bộ môn Kỹ thuật phần mềm, Khoa CNTT — Trường ĐH Công Thương TP.HCM)  
**Nền tảng công nghệ:** ASP.NET MVC 5 (C#, .NET Framework 4.7.2), Entity Framework 6.4.4 (**EF Designer from Database — `.edmx`**), ASP.NET Web API 2, SQL Server, Bootstrap 5, Razor View Engine.

---

## PHẦN 1. QUY ĐỊNH TRÌNH BÀY FILE WORD (BẮT BUỘC THEO MẪU HUIT)

Khi biên tập báo cáo `.docx` theo mẫu của khoa, áp dụng chính xác các thông số sau:

| Hạng mục | Quy chuẩn theo mẫu HUIT |
| :--- | :--- |
| **Lề trang (Margins)** | Left: `3 cm` · Top: `3 cm` · Bottom: `3 cm` · Right: `2 cm` |
| **Font chữ & Cỡ chữ** | `Times New Roman`, size `13 pt` |
| **Đoạn văn (Paragraph)** | Before: `0 pt` · After: `0 pt` · Line spacing: `1.5 lines` |
| **Mục lục** | Đánh mục lục tự động (Table of Contents từ Heading 1, 2, 3) |
| **Đánh số trang** | Vị trí: **Top – Center** (chèn Section Break giữa trang trước Chương 1 và Chương 1) |
| **Định dạng số trang** | Từ **Mục lục** đến trước **Chương 1**: chữ số La Mã (`i, ii, iii, ...`)<br>Từ **Chương 1** đến hết: chữ số Ả Rập (`1, 2, 3, ...`) |
| **Trang bìa** | Quốc hiệu/Tên trường HUIT + Logo + Tiêu đề **BÁO CÁO ĐỒ ÁN MÔN HỌC LẬP TRÌNH WEB** + Đề tài + GVHD + Danh sách nhóm (MSSV – Họ tên – Nhóm trưởng) + Bảng phân công nhiệm vụ + Danh mục hình ảnh |

---

## PHẦN 2. ĐỐI CHIẾU ĐỀ CƯƠNG (0101002921) & TIÊU CHÍ CHẤM ĐIỂM

### 2.1. Ánh xạ chuẩn đầu ra (CLO1 – CLO2 – CLO3) và Rubric đồ án nhóm (`R3_BTN`)

> **Lưu ý khi đọc Rubric trong đề cương:** Bảng Rubric `R3_BTN` ở trang 7 có 2 dòng ghi chú nhầm chữ *"WPF / MVVM"* từ mẫu môn học khác; nhưng nội dung chi tiết ở Chương 1–5 (trang 2–4) và mẫu báo cáo Word quy định rõ trọng tâm chấm đồ án là **ASP.NET MVC 5, Razor, Data Annotation, Entity Framework / LINQ, Session/Cookie và Web API CRUD**.

| Chuẩn đầu ra / Trọng số | Tiêu chí cốt lõi theo Đề cương & Mẫu Word | Minh chứng thực tế trong mã nguồn `FashionStore` |
| :--- | :--- | :--- |
| **CLO1 (20%)**<br>*Áp dụng khái niệm, đối tượng .NET Web* | Mô hình MVC, Routing, Controller/Action, Razor, Layout & Partial View, ViewBag/ViewData/ViewModel, Data Annotation, Session/Cookie | - `App_Start/RouteConfig.cs`, `WebApiConfig.cs`, `UnityConfig.cs`<br>- `Views/Shared/_Layout.cshtml`, `_AdminLayout.cshtml`, Partial View `_CategoryMenu.cshtml`<br>- ViewModels có Data Annotation: `ProductViewModel.cs`, `ApiDtos.cs`, `LoginViewModel.cs`, `CheckoutViewModel.cs`<br>- Cookie RememberMe: `Utilities/Security/CookieHelper.cs`, `AccountController.cs`<br>- Session Auth & Giỏ hàng: `AuthorizeRoleAttribute.cs`, `CartController.cs` |
| **CLO2 (60%)**<br>*Cài đặt chính xác chức năng & CSDL EF/LINQ + Web API* | Kết nối SQL Server qua EF 6 (`DbContext`), truy vấn LINQ, CRUD Admin, Giỏ hàng & Đặt hàng, Tìm kiếm/Lọc/Phân trang, Web API (`GET/POST/PUT/DELETE`), tính năng nâng cao | - `Models/FashionStoreModel.edmx` + `eFashionStoreEntities` + `Data/ApplicationDbContext.cs` (38 `DbSet<>`), `Migrations/eFashionStore_FullSetup.sql`<br>- LINQ & Repository/UnitOfWork/Service: `Services/Implementations/ProductService.cs`, `OrderService.cs`, `CategoryService.cs`<br>- Storefront: `HomeController.cs`, `ProductController.cs`, `CartController.cs`, `OrderController.cs`, `PaymentController.cs`, `ReturnController.cs`, `WishlistController.cs`<br>- Admin CRUD + Upload ảnh Server: `AdminProductController.cs`, `AdminCategoryController.cs`, `AdminOrderController.cs`, `AdminDashboardController.cs`<br>- Web API CRUD & Trang kiểm thử: `ProductsApiController.cs`, `CategoriesApiController.cs`, `AdminApiTesterController.cs` |
| **CLO3 (20%)**<br>*Hợp tác, tổ chức & trình bày nhóm* | Phân công nhiệm vụ rõ ràng, báo cáo đúng format HUIT, vấn đáp nắm vững luồng xử lý | - Tài liệu hướng dẫn cấu trúc 5 chương + bảng phân công gợi ý cho nhóm 4–5 sinh viên bên dưới |

### 2.2. Kiểm tra chéo 100% chi tiết các chương trong Đề cương

- **Chương 1 (Tổng quan ASP.NET MVC):** `RouteConfig.cs` (MVC Routing), `WebApiConfig.cs` (Attribute + Convention Web API Routing), `Global.asax.cs` (Application_Start, PostAuthorizeRequest).
- **Chương 2 (Mô hình MVC):**
  - Controller & Action (`ActionResult`, `JsonResult`, `HttpNotFound`, `[ChildActionOnly]`).
  - View & Razor (`_Layout.cshtml`, `_AdminLayout.cshtml`, Views mạnh kiểu `@model`).
  - Partial View (`_CategoryMenu.cshtml` cho menu 2 cấp động, `_GalleryImagesSection.cshtml`).
  - Model & Data Annotation (`ProductViewModel`, `RegisterViewModel`, `CheckoutViewModel`, `ApiDtos`).
  - Truyền nhận dữ liệu (`ViewBag`, strongly-typed `ViewModel`, Model Binding).
- **Chương 3 (Làm việc với CSDL):**
  - Chuỗi kết nối EF Designer `eFashionStoreEntities` (`providerName="System.Data.EntityClient"`) và `DefaultConnection` trong `Web.config`.
  - Mô hình **EF Designer from Database** (`Models/FashionStoreModel.edmx`, `eFashionStoreEntities`, 38 Entity sinh từ T4 + Partial Validation trong `Models/Entities/EntityExtensions.cs`) + `ApplicationDbContext` + Repository/UnitOfWork + LINQ (`Where`, `Include`, `OrderBy`, `Skip/Take`, `GroupBy`, `Sum`, `Any`).
- **Chương 4 (Xây dựng ứng dụng):**
  - Form (`@Html.BeginForm`, `@Html.AntiForgeryToken()`, `enctype="multipart/form-data"`).
  - Session (`UserId`, `Role`, `GuestCart` trong `CartController.cs` tự đồng bộ vào DB khi đăng nhập, `CouponCode`).
  - Cookie (`CookieHelper.cs` lưu ghi nhớ tên đăng nhập an toàn, không lưu mật khẩu).
  - Chức năng khách hàng & nhà quản lý đầy đủ, phân quyền qua `[AuthorizeRole("Admin")]` và hệ thống `Permission` / `RolePermission`.
- **Chương 5 (Web API với ASP.NET):**
  - `ProductsApiController` (`/api/products`) & `CategoriesApiController` (`/api/categories`) hỗ trợ đủ `GET`, `POST`, `PUT`, `DELETE` trả JSON.
  - Trang kiểm thử Web API tích hợp sẵn trong Admin (`/AdminApiTester`) phục vụ trình diễn mục **5.2.2 Kiểm thử API**.

---

## PHẦN 3. NỘI DUNG CHI TIẾT CHO 5 CHƯƠNG BÁO CÁO WORD

### Gợi ý Bảng phân công nhóm (đầu báo cáo)
| STT | Vai trò gợi ý | Phần việc phụ trách chính |
| :--- | :--- | :--- |
| 1 | Nhóm trưởng (Kiến trúc & CSDL) | Thiết kế ERD 38 bảng, `ApplicationDbContext`, Repository/UnitOfWork, Migration SQL, tích hợp & kiểm thử tổng thể |
| 2 | Thành viên 2 (Storefront & UI) | Giao diện `_Layout.cshtml`, menu 2 cấp `_CategoryMenu.cshtml`, trang chủ, lọc/tìm kiếm/phân trang sản phẩm |
| 3 | Thành viên 3 (Nghiệp vụ Mua hàng) | Đăng ký/Đăng nhập, Cookie/Session, Giỏ hàng Session (`CartController`), Đặt hàng (`OrderController`), Thanh toán VietQR & Đổi/trả |
| 4 | Thành viên 4 (Admin & Web API) | Hệ thống Admin (`AdminDashboard`, `AdminProduct` + Upload ảnh, `AdminOrder`, `AdminCategory`), Web API CRUD + `AdminApiTester`, tổng hợp báo cáo Word |

---

### CHƯƠNG 1: TỔNG QUAN ĐỀ TÀI
- **1.1. Lý do chọn đề tài:** Nhu cầu mua sắm thời trang trực tuyến phát triển mạnh; các cửa hàng vừa và nhỏ cần một hệ thống vừa bán hàng trực tuyến cho khách, vừa quản lý chặt chẽ biến thể (Size/Màu/SKU), tồn kho, nhập hàng, khuyến mãi, đơn hàng và hậu mãi (đổi/trả, hoàn tiền).
- **1.2. Mục tiêu đồ án:** Xây dựng ứng dụng web thương mại điện tử thời trang **FashionStore** theo chuẩn ASP.NET MVC 5 + Entity Framework 6 + Web API 2, đáp ứng đầy đủ CRUD, phân quyền RBAC, giỏ hàng Session/DB, thống kê doanh thu và API RESTful.

---

### CHƯƠNG 2: PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG

#### 2.1. Sơ đồ Use Case tổng quát (UML Use Case)
*(Sinh viên có thể render sơ đồ Mermaid dưới đây hoặc vẽ lại bằng Draw.io / StarUML để dán vào mục 2.1 của Word)*

```mermaid
flowchart LR
    Guest([Khách vãng lai])
    Customer([Khách hàng])
    Admin([Quản trị viên])

    subgraph FashionStoreSystem[Hệ thống Web Bán Thời Trang FashionStore]
        UC1(Xem trang chủ, menu 2 cấp, bộ sưu tập)
        UC2(Tìm kiếm, lọc đa tiêu chí, xem chi tiết biến thể)
        UC3(Thêm/cập nhật giỏ hàng bằng Session)
        UC4(Đăng ký / Đăng nhập / Quên mật khẩu)
        UC5(Quản lý tài khoản, sổ địa chỉ, yêu thích)
        UC6(Đặt hàng, áp mã giảm giá, thanh toán COD / VietQR)
        UC7(Theo dõi đơn hàng, yêu cầu đổi trả, đánh giá sản phẩm)
        UC8(Thống kê Dashboard doanh thu & đơn hàng)
        UC9(Quản lý Sản phẩm, Danh mục, Hãng, Chất liệu, Biến thể & Upload ảnh)
        UC10(Quản lý Kho, Phiếu nhập, Khuyến mãi, Mã giảm giá)
        UC11(Quản lý Đơn hàng, Vận chuyển, Đổi trả, Phân quyền & Nhật ký)
        UC12(Kiểm thử CRUD Web API)
    end

    Guest --> UC1
    Guest --> UC2
    Guest --> UC3
    Guest --> UC4

    Customer --> UC1
    Customer --> UC2
    Customer --> UC5
    Customer --> UC6
    Customer --> UC7

    Admin --> UC8
    Admin --> UC9
    Admin --> UC10
    Admin --> UC11
    Admin --> UC12
```

#### 2.2. Sơ đồ Thực thể Liên kết (ERD — Nhóm bảng cốt lõi)
*(Sinh viên có thể mở trực tiếp `FashionStore/Models/FashionStoreModel.edmx` trong Visual Studio để chụp ảnh sơ đồ EF Designer 38 bảng, hoặc tạo Database Diagram trong SSMS / dùng sơ đồ Mermaid nhóm cốt lõi bên dưới để dán vào mục 2.2)*

```mermaid
erDiagram
    Role ||--o{ User : has
    User ||--o{ Address : owns
    User ||--o{ Cart : owns
    User ||--o{ Order : places
    User ||--o{ Wishlist : saves
    Category ||--o{ Category : parent_of
    Category ||--o{ Product : classifies
    Brand ||--o{ Product : manufactures
    Material ||--o{ Product : uses
    Product ||--o{ ProductVariant : has
    Size ||--o{ ProductVariant : defines
    Color ||--o{ ProductVariant : defines
    Product ||--o{ ProductImage : has
    Collection ||--o{ ProductCollection : includes
    Product ||--o{ ProductCollection : belongs_to
    Cart ||--o{ CartItem : contains
    Product ||--o{ CartItem : referenced_by
    ProductVariant ||--o{ CartItem : variant_selected
    Order ||--o{ OrderDetail : consists_of
    Product ||--o{ OrderDetail : ordered_in
    ProductVariant ||--o{ OrderDetail : variant_ordered
    Order ||--o{ Payment : paid_by
    Order ||--o{ Shipment : shipped_by
    Order ||--o{ Return : requests
    Coupon ||--o{ CouponUsage : tracks
    User ||--o{ ProductReview : writes
    Product ||--o{ ProductReview : receives
```

#### 2.3. Mô tả chi tiết các bảng dữ liệu (Tổng cộng 38 bảng nghiệp vụ chuẩn hóa)

##### 1. Bảng `Role` & `User` (Người dùng & Vai trò)
| Bảng | Tên trường | Kiểu dữ liệu | Khóa | Mô tả |
| :--- | :--- | :--- | :--- | :--- |
| `Role` | `Id` | `INT IDENTITY` | `PK` | Mã vai trò (`1=Admin`, `2=User`) |
| `Role` | `RoleName` | `NVARCHAR(50)` | `UQ` | Tên vai trò |
| `Role` | `Description` | `NVARCHAR(255)` | | Mô tả vai trò |
| `User` | `Id` | `INT IDENTITY` | `PK` | Mã người dùng |
| `User` | `Username` | `NVARCHAR(50)` | `UQ` | Tên đăng nhập |
| `User` | `Email` | `NVARCHAR(100)` | `UQ` | Địa chỉ email |
| `User` | `PasswordHash` | `NVARCHAR(255)` | | Mật khẩu đã băm bằng BCrypt |
| `User` | `FullName` | `NVARCHAR(100)` | | Họ và tên |
| `User` | `Phone` | `NVARCHAR(20)` | | Số điện thoại |
| `User` | `RoleId` | `INT` | `FK` | Tham chiếu `Role(Id)` |
| `User` | `IsActive` | `BIT` | | Trạng thái hoạt động |
| `User` | `CreatedDate` | `DATETIME` | | Ngày tạo tài khoản |

##### 2. Bảng `Category` (Danh mục 2 cấp)
| Tên trường | Kiểu dữ liệu | Khóa | Mô tả |
| :--- | :--- | :--- | :--- |
| `Id` | `INT IDENTITY` | `PK` | Mã danh mục |
| `CategoryName` | `NVARCHAR(100)` | `UQ` | Tên danh mục (*Áo Thời Trang*, *Áo Nam*, *Áo Nữ*...) |
| `Slug` | `NVARCHAR(200)` | `IX` | Đường dẫn thân thiện URL (`ao-nam`, `quan-nu`...) |
| `ParentCategoryId` | `INT NULL` | `FK` | Self-FK tham chiếu `Category(Id)` tạo cây 2 cấp |
| `DisplayOrder` | `INT` | | Thứ tự hiển thị menu |
| `IsActive` | `BIT` | | Trạng thái kích hoạt |

##### 3. Bảng `Product`, `Brand`, `Material`, `ProductVariant`, `ProductImage`
| Bảng | Tên trường | Kiểu dữ liệu | Khóa | Mô tả |
| :--- | :--- | :--- | :--- | :--- |
| `Brand` | `Id`, `BrandName`, `Slug`, `Origin` | `INT`, `NVARCHAR` | `PK`, `UQ` | Thông tin thương hiệu (*Routine*, *Coolmate*, *Uniqlo*, *Zara*, *H&M*) |
| `Material` | `Id`, `MaterialName`, `CareInstructions` | `INT`, `NVARCHAR` | `PK`, `UQ` | Chất liệu vải & hướng dẫn bảo quản (*Cotton*, *Denim*, *Linen*, *Kaki*, *Lụa*) |
| `Product` | `Id` | `INT IDENTITY` | `PK` | Mã sản phẩm |
| `Product` | `ProductName` | `NVARCHAR(200)` | | Tên sản phẩm |
| `Product` | `SKU` | `NVARCHAR(50)` | `UQ` | Mã hàng chuẩn hóa (VD: `AO-NAM-001`) |
| `Product` | `Price` / `DiscountPrice` / `CostPrice` | `DECIMAL(18,2)` | | Giá niêm yết, giá khuyến mãi, giá vốn |
| `Product` | `CategoryId` / `BrandId` / `MaterialId` | `INT` | `FK` | Liên kết `Category`, `Brand`, `Material` |
| `Product` | `TargetGender` / `Season` | `NVARCHAR` | | Đối tượng (*Nam/Nữ/Unisex*) & mùa (*Xuân-Hè/Thu-Đông/Quanh năm*) |
| `Product` | `ImageUrl`, `Detail1`, `Detail2` | `NVARCHAR(255)` | | Ảnh đại diện chính & 2 ảnh chi tiết |
| `Product` | `Stock`, `Featured`, `IsActive` | `INT`, `BIT` | | Tồn kho tổng, nổi bật, kích hoạt |
| `ProductVariant` | `Id`, `ProductId`, `SizeId`, `ColorId`, `SKU`, `Price`, `Stock` | `INT`, `NVARCHAR`, `DECIMAL` | `PK`, `FK` | Biến thể theo `Size` + `Color` (`120` biến thể cho `20` sản phẩm) |
| `ProductImage` | `Id`, `ProductId`, `ColorId`, `ImageUrl`, `IsPrimary`, `DisplayOrder` | `INT`, `NVARCHAR`, `BIT` | `PK`, `FK` | Thư viện nhiều ảnh cho từng sản phẩm (`60` ảnh) |

##### 4. Bảng `Cart`, `CartItem`, `Order`, `OrderDetail`, `Payment`, `Coupon`
| Bảng | Tên trường chính | Khóa | Mô tả |
| :--- | :--- | :--- | :--- |
| `Cart` / `CartItem` | `Id`, `UserId`, `CartId`, `ProductId`, `ProductVariantId`, `Quantity`, `AddedDate` | `PK`, `FK` | Giỏ hàng người dùng đã đăng nhập (khách vãng lai lưu bằng `Session["GuestCart"]` và tự đồng bộ vào `Cart` khi đăng nhập) |
| `Order` | `Id`, `UserId`, `OrderDate`, `TotalAmount`, `DiscountAmount`, `Status`, `PaymentMethod`, `ShippingAddress`, `RecipientName`, `RecipientPhone`, `CouponId` | `PK`, `FK` | Đơn đặt hàng & thông tin giao nhận |
| `OrderDetail` | `Id`, `OrderId`, `ProductId`, `ProductVariantId`, `Quantity`, `UnitPrice`, `SubTotal` | `PK`, `FK` | Chi tiết từng dòng sản phẩm & biến thể trong đơn hàng |
| `Payment` | `Id`, `OrderId`, `PaymentMethod`, `TransactionId`, `Amount`, `Status`, `PaidDate` | `PK`, `FK` | Giao dịch thanh toán (COD / SePay VietQR) |
| `Coupon` | `Id`, `Code`, `DiscountType`, `DiscountValue`, `MinimumOrderAmount`, `StartDate`, `EndDate`, `IsActive` | `PK`, `UQ` | Mã giảm giá áp dụng ở Giỏ hàng & Thanh toán |

##### 5. Các bảng mở rộng nghiệp vụ đầy đủ
- **Bộ sưu tập & Đánh giá:** `Collection`, `ProductCollection`, `ProductReview`, `ReviewImage`, `ReviewComment`, `ReviewHelpful`, `ReviewReport`.
- **Kho & Nhà cung cấp:** `Supplier`, `StockReceipt`, `StockReceiptDetail`, `InventoryTransaction`.
- **Khuyến mãi & Hậu mãi:** `Promotion`, `PromotionTarget`, `CouponUsage`, `Shipment`, `Return`, `Refund`, `Wishlist`, `Address`.
- **Phân quyền & Giám sát hệ thống:** `Permission`, `RolePermission`, `AuditLog`.

---

### CHƯƠNG 3: CÔNG NGHỆ ÁP DỤNG VÀ MÔ TẢ CHỨC NĂNG

#### 3.1. Công nghệ và Công cụ sử dụng
- **Backend:** C#, ASP.NET MVC `5.2.9`, ASP.NET Web API `5.2.9`, Unity IoC (`5.11.x`), BCrypt.Net-Next (`4.0.3`), NLog (`4.7.15`).
- **CSDL & ORM:** Microsoft SQL Server, Entity Framework `6.4.4` (**EF Designer from Database `.edmx`** + `eFashionStoreEntities` + LINQ + Repository & UnitOfWork Pattern).
- **Frontend:** HTML5, CSS3, Bootstrap 5, JavaScript/jQuery, font chữ Việt hóa `Be Vietnam Pro` + `Lora`, Razor View Engine (`.cshtml`).
- **Môi trường phát triển:** Microsoft Visual Studio, IIS Express.

#### 3.2. Danh sách ảnh chụp màn hình cần đưa vào mục 3.2 & 3.3 của báo cáo
1. **Trang chủ & Menu 2 cấp động:** Giao diện Hero Banner, danh mục sản phẩm nổi bật, **Menu đa cấp "Sản phẩm"** xổ xuống nhóm cha (*Áo Thời Trang*, *Quần Thời Trang*, *Váy & Đầm*) -> nhóm con (*Áo Nam*, *Áo Nữ*...).
2. **Tìm kiếm, Lọc đa tiêu chí & Phân trang (`/Product`):** Thanh tìm kiếm Live Search gợi ý tức thì + bộ lọc theo Danh mục, Thương hiệu, Chất liệu, Đối tượng, Size, Màu sắc, Khoảng giá + chuyển chế độ xem Grid/List.
3. **Chi tiết sản phẩm (`/Product/Details/1`):** Gallery ảnh, chọn biến thể Size/Màu cập nhật giá & tồn kho theo thời gian thực, SKU và đánh giá.
4. **Đăng nhập / Đăng ký (`/Account/Login`, `/Account/Register`):** Form có Data Annotation validation, Cookie RememberMe tên đăng nhập và khóa tạm thời khi nhập sai quá 5 lần.
5. **Giỏ hàng Session (`/Cart`):** Thêm sản phẩm **trước khi đăng nhập** (badge góc trên phải nhảy số ngay nhờ `Session["GuestCart"]`), tăng/giảm số lượng, xóa item, áp mã giảm giá.
6. **Thanh toán & Đặt hàng (`/Order/Checkout`, `/Order/Confirmation`):** Sau khi bấm thanh toán -> tự chuyển qua Login kèm `returnUrl` -> tự đồng bộ giỏ hàng Session vào DB -> chọn địa chỉ, phương thức COD hoặc VietQR và lưu hóa đơn.
7. **Quản trị CRUD Sản phẩm & Upload ảnh (`/AdminProduct`, `/AdminProduct/Create`):** Danh sách phân trang, form tạo/sửa hỗ trợ **chọn ảnh sẵn có hoặc Upload trực tiếp file ảnh từ máy lên thư mục `~/Image/Uploads` trên Server**.
8. **Quản trị CRUD Danh mục 2 cấp (`/AdminCategory`):** Xem/Thêm/Sửa/Xóa danh mục cha–con cập nhật trực tiếp lên menu trang chủ.
9. **Quản trị Đơn hàng (`/AdminOrder`):** Xem chi tiết đơn, cập nhật trạng thái xử lý & giao hàng.
10. **Báo cáo Thống kê Dashboard (`/AdminDashboard`) (Mục 3.3 nâng cao):** Biểu đồ doanh thu theo tháng, tỷ lệ trạng thái đơn hàng, KPI doanh thu hôm nay/tháng này, top sản phẩm bán chạy.
11. **Lịch sử mua hàng, Yêu thích & Đổi/trả (`/Order/MyOrders`, `/Wishlist`, `/Return/MyReturns`) (Mục 3.3 nâng cao).**
12. **Kiểm thử Web API CRUD (`/AdminApiTester`) (Đáp ứng Chương 5 đề cương):** Giao diện gửi `GET / POST / PUT / DELETE` tới `/api/products` và `/api/categories`, hiển thị HTTP Status code, latency (`ms`) và JSON response trực quan.

---

### CHƯƠNG 4: HƯỚNG DẪN CÀI ĐẶT VÀ VẬN HÀNH

1. **Chuẩn bị môi trường:** Cài đặt Microsoft Visual Studio (2019 trở lên) với workload ASP.NET và Microsoft SQL Server (2016/2019/2022 hoặc SQL Server Express / LocalDB).
2. **Nạp cơ sở dữ liệu bằng 1 file duy nhất:** Mở SQL Server Management Studio (SSMS), mở và thực thi file:
   `FashionStore/Migrations/eFashionStore_FullSetup.sql`
   *(Script sẽ tự động tạo database `eFashionStore`, 38 bảng nghiệp vụ cùng toàn bộ dữ liệu mẫu: 7 danh mục, 5 thương hiệu, 5 chất liệu, 13 size, 8 màu, 20 sản phẩm, 120 biến thể, 60 hình ảnh, 3 bộ sưu tập, 14 quyền và 2 tài khoản mẫu).*
3. **Cấu hình chuỗi kết nối (`Web.config`):** Mở `FashionStore/Web.config`, kiểm tra thẻ `<connectionStrings>` chứa chuỗi kết nối EF Designer `eFashionStoreEntities` (`System.Data.EntityClient`):
   ```xml
   <add name="eFashionStoreEntities"
        connectionString="metadata=res://*/Models.FashionStoreModel.csdl|res://*/Models.FashionStoreModel.ssdl|res://*/Models.FashionStoreModel.msl;provider=System.Data.SqlClient;provider connection string=&quot;data source=localhost;initial catalog=eFashionStore;integrated security=True;MultipleActiveResultSets=True;App=EntityFramework&quot;"
        providerName="System.Data.EntityClient" />
   ```
   *(Thay `data source=localhost` bên trong `provider connection string` bằng tên Instance SQL Server trên máy nếu khác, ví dụ `.\SQLEXPRESS` hoặc `(localdb)\MSSQLLocalDB`).*
4. **Mở Solution & Build:** Mở file `FashionStore.sln` bằng Visual Studio, chọn `Build -> Build Solution` (hoặc nhấn `Ctrl + Shift + B`) để khôi phục/kiểm tra build sạch `0 Error(s)`.
5. **Chạy ứng dụng (IIS Express):** Nhấn `F5` (hoặc `Ctrl + F5`). Tài khoản mẫu để kiểm thử:
   - **Quản trị viên (Admin):** `admin` / `Admin@123` (truy cập trang quản trị tại `/AdminDashboard`).
   - **Khách hàng (User):** `testuser` / `Test@123`.

---

### CHƯƠNG 5: TỔNG KẾT
- **5.1. Kết quả đạt được:** Hệ thống hoàn thiện 100% các chức năng cốt lõi theo đề cương học phần (MVC 5, EF6 Designer from Database `.edmx` & `eFashionStoreEntities`, LINQ, Partial View menu 2 cấp động, Data Annotation, Session Giỏ hàng & Cookie, Upload ảnh Server, Web API CRUD đầy đủ + trang kiểm thử `/AdminApiTester`, cùng 38 bảng CSDL nghiệp vụ cửa hàng thời trang chuẩn hóa).
- **5.2. Hạn chế và Hướng phát triển:** Tích hợp thêm cổng thanh toán quốc tế (VNPay/MoMo chính thức), triển khai gợi ý sản phẩm theo lịch sử xem, và đóng gói Docker/CI-CD triển khai lên Cloud.
