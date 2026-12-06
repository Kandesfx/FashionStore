# TÀI LIỆU TÓM TẮT THIẾT KẾ VÀ GIAO DIỆN HỆ THỐNG FASHIONSTORE

> **Dự án:** FashionStore - Hệ thống Website Thương mại Điện tử Thời trang Cao cấp  
> **Nền tảng:** ASP.NET MVC 5 (.NET Framework 4.7.2), Entity Framework 6 (Code First)  
> **Công nghệ giao diện:** Bootstrap 5.3.3, CSS3, FontAwesome 6.4.0, Google Fonts, jQuery  

---

## 1. TỔNG QUAN HỆ THỐNG THIẾT KẾ (DESIGN SYSTEM)

### 1.1. Phong cách thiết kế (Design Philosophy)
Giao diện FashionStore được xây dựng theo phong cách **Modern Luxury & Minimalism** (Hiện đại, Sang trọng và Tối giản), lấy cảm hứng từ các thương hiệu thời trang cao cấp quốc tế:
- **Khoảng trắng thông thoáng (Negative Space):** Tối ưu bố cục để hình ảnh sản phẩm nổi bật và thu hút mắt nhìn.
- **Hình ảnh sắc nét:** Sử dụng các khung hiển thị ảnh lớn, hỗ trợ hover đổi ảnh (Second Image Preview) và gallery xem chi tiết.
- **Tương tác tinh tế (Micro-interactions):** Hiệu ứng hover mềm mại, chuyển màu ánh kim (Gold Accent), bóng đổ nhẹ (Soft Box-shadow) và animation trượt mượt mà.

### 1.2. Bảng màu chuẩn (Color Palette)

| Tên màu | Mã màu HEX | Vai trò trong hệ thống |
| :--- | :--- | :--- |
| **Primary Black** | `#1a1a1a` | Màu nhận diện chủ đạo, thanh điều hướng Top Bar, tiêu đề chính, nút hành động chính |
| **Secondary Dark** | `#2d2d2d` | Màu chuyển sắc (Gradient) cho Header và Footer |
| **Accent Gold** | `#c9a063` | Màu điểm nhấn thương hiệu (Champagne Gold), nút CTA đặc biệt, icon active, viền hover |
| **Accent Red** | `#e74c3c` | Thẻ giảm giá (Sale Badge), giá khuyến mãi, thông báo cảnh báo/lỗi |
| **Neutral Dark** | `#333333` | Màu chữ nội dung chính (Body text) đảm bảo độ tương phản cao |
| **Neutral Muted** | `#666666` | Màu chữ phụ, mô tả ngắn, breadcrumb, giá gốc gạch ngang |
| **Border Light** | `#e5e5e5` | Đường viền ngăn cách card sản phẩm, bảng biểu |
| **Background Light** | `#f8f9fa` | Màu nền phân vùng phụ (Feature Section, Latest Products, nền trang giỏ hàng) |
| **Pure White** | `#ffffff` | Màu nền chính cho thẻ sản phẩm, form nhập liệu, popup |

### 1.3. Nghệ thuật chữ (Typography)
Hệ thống kết hợp hài hòa giữa 2 bộ font chữ tiêu chuẩn:
- **`'Playfair Display', serif`**: Font chữ có chân mang âm hưởng cổ điển, thanh lịch và quý phái. Dùng cho các tiêu đề lớn (`h1`, `h2`), banner Hero Slider, tên thương hiệu.
- **`'Inter', sans-serif`**: Font chữ không chân chuẩn công nghệ hiện đại. Dùng cho nội dung bài viết, thông số sản phẩm, menu điều hướng, nút bấm và form nhập liệu để đảm bảo độ đọc tối ưu trên mọi màn hình.

---

## 2. SƠ ĐỒ KIẾN TRÚC GIAO DIỆN (SITEMAP)

```mermaid
graph TD
    Root["FashionStore Web Application"] --> Storefront["1. Phân hệ Khách hàng (Storefront)"]
    Root --> AdminPanel["2. Phân hệ Quản trị (Admin Panel)"]

    Storefront --> SF_Home["Trang chủ (Home/Index)"]
    Storefront --> SF_Catalog["Danh mục & Tìm kiếm (Product/Index)"]
    Storefront --> SF_Detail["Chi tiết sản phẩm (Product/Details)"]
    Storefront --> SF_Cart["Giỏ hàng (Cart/Index)"]
    Storefront --> SF_Checkout["Đặt hàng & Thanh toán (Order/Checkout)"]
    Storefront --> SF_Payment["Cổng thanh toán MoMo (MomoQr / MomoReturn)"]
    Storefront --> SF_Account["Tài khoản cá nhân (Account/Profile / Login / Register)"]
    Storefront --> SF_Orders["Quản lý đơn mua (Order/MyOrders / Details)"]

    AdminPanel --> AD_Dashboard["Bảng điều khiển KPI (AdminDashboard/Index)"]
    AdminPanel --> AD_Product["Quản lý sản phẩm (AdminProduct)"]
    AdminPanel --> AD_Order["Quản lý đơn hàng (AdminOrder)"]
    AdminPanel --> AD_Inventory["Quản lý kho hàng (AdminInventory)"]
    AdminPanel --> AD_Marketing["Khuyến mãi & Voucher (AdminCoupon / Promotion)"]
    AdminPanel --> AD_Review["Kiểm duyệt đánh giá (AdminReview)"]
    AdminPanel --> AD_User["Quản lý người dùng (AdminUser)"]
```

---

## 3. CHI TIẾT GIAO DIỆN PHÂN HỆ KHÁCH HÀNG (STOREFRONT UI)

### 3.1. Khung giao diện dùng chung (Customer Layout)
- **File mã nguồn:** `Views/Shared/_Layout.cshtml`
- **Các thành phần cấu thành:**
  1. **Top Bar:** Dải màu đen than phía trên cùng hiển thị cam kết *"Miễn phí vận chuyển toàn quốc cho đơn hàng từ 500k"* kèm số hotline hỗ trợ.
  2. **Main Header:**
     - **Logo:** Chữ thời trang FashionStore lồng icon giỏ hàng.
     - **Search Bar:** Ô tìm kiếm tức thời với icon kính lúp.
     - **User Actions:** Nút đăng nhập/đăng ký hoặc Menu dropdown tài khoản cá nhân.
     - **Cart Badge:** Icon giỏ hàng hiển thị badge số lượng sản phẩm realtime (AJAX).
  3. **Main Navigation Bar:** Thanh menu danh mục sản phẩm (Áo Nam, Áo Nữ, Váy, Quần, Phụ Kiện, Bộ Sưu Tập Mới, Khuyến Mãi).
  4. **Footer:** Bố cục 4 cột (Giới thiệu thương hiệu, Danh mục nổi bật, Chính sách hỗ trợ khách hàng, Đăng ký nhận bản tin khuyến mãi & Liên kết mạng xã hội).

---

### 3.2. Trang Chủ (Home Page)
- **File mã nguồn:** `Views/Home/Index.cshtml`
- **Khối chức năng & Giao diện:**
  - **Hero Slider Banner:** Khung ảnh lớn chiều cao 600px, tiêu đề Typography lớn Playfair Display, nút bấm CTA mạ vàng *"Khám phá ngay"*.
  - **Features Grid:** 4 khối cam kết chất lượng chuẩn quốc tế:
    - *Giao hàng hỏa tốc:* Miễn phí cho đơn hàng đủ điều kiện.
    - *Đổi trả dễ dàng:* Trong vòng 30 ngày.
    - *Thanh toán bảo mật:* Đa phương thức (COD, MoMo, Chuyển khoản).
    - *Hỗ trợ tận tâm:* Đội ngũ tư vấn 24/7.
  - **Danh Mục Nổi Bật (Categories Grid):** Hiển thị các khối danh mục dạng thẻ ảnh bắt mắt.
  - **Sản Phẩm Nổi Bật (Featured Products):** Lưới sản phẩm được yêu thích nhất.
  - **Sản Phẩm Mới Nhất (Latest Products):** Nền màu xám sáng `#f8f9fa` làm dịu mắt và tạo sự phân cách tự nhiên.

---

### 3.3. Trang Cửa Hàng & Lọc Sản Phẩm (Catalog / Shop Page)
- **File mã nguồn:** `Views/Product/Index.cshtml`
- **Khối chức năng & Giao diện:**
  - **Sidebar Bộ lọc đa tiêu chí (Trái):**
    - Lọc theo Danh mục (Categories) có đếm số lượng mặt hàng.
    - Lọc theo Khoảng giá (Price Range).
    - Lọc theo Kích thước (Size: S, M, L, XL, XXL) và Màu sắc (Color).
  - **Khu vực hiển thị danh sách (Phải):**
    - Thanh điều khiển: Đếm kết quả tìm kiếm, Dropdown sắp xếp (Mới nhất, Giá tăng/giảm dần, Tên A-Z).
    - Thẻ sản phẩm (Product Card):
      - Ảnh sản phẩm hỗ trợ hover chuyển sang ảnh góc nhìn thứ 2.
      - Nhãn giảm giá (Sale Badge) hoặc hàng mới (New Badge).
      - Đánh giá sao trung bình (1-5 sao vàng).
      - Giá bán hiện tại (đỏ) và giá niêm yết (gạch ngang).
      - Nút xem chi tiết hoặc thêm nhanh vào giỏ hàng.
    - Bộ phân trang tùy biến (`Pagination-custom`).

---

### 3.4. Trang Chi Tiết Sản Phẩm (Product Details Page)
- **File mã nguồn:** `Views/Product/Details.cshtml`
- **Khối chức năng & Giao diện:**
  - **Breadcrumbs:** Thanh điều hướng phân cấp (Trang chủ > Danh mục > Tên sản phẩm).
  - **Thư viện ảnh sản phẩm (Gallery):**
    - Khung ảnh đại diện kích thước lớn, độ phân giải cao.
    - Dải thumbnail bên dưới cho phép nhấp chọn chuyển ảnh tức thời.
  - **Khu vực thông tin & Chọn biến thể:**
    - Tên sản phẩm, mã SKU, trạng thái tồn kho (Còn hàng / Tạm hết hàng).
    - Đánh giá: Sao vàng trung bình và tổng số lượt nhận xét.
    - Khối giá tiền nổi bật: Giá khuyến mãi to bản màu đỏ `#e74c3c`.
    - **Color Swatches:** Các nút tròn hiển thị trực tiếp màu sắc thực tế (Đen, Trắng, Be, Xanh Navy...).
    - **Size Selector:** Nút chọn kích cỡ dạng thẻ bo góc, tự động vô hiệu hóa nếu cỡ đó hết hàng.
    - **Quantity Input:** Bộ tăng/giảm số lượng có kiểm tra giới hạn tồn kho.
    - **Action Buttons:** Nút *"Thêm vào giỏ hàng"* (Icon túi mua sắm) và nút *"Mua ngay"*.
  - **Tabs Chi tiết & Đánh giá (Review System):**
    - *Tab 1 - Mô tả:* Thông tin chất liệu vải, bảng hướng dẫn chọn kích cỡ, quy cách giặt ủi.
    - *Tab 2 - Đánh giá từ khách hàng:* Thống kê tỷ lệ đánh giá sao, danh sách phản hồi kèm hình ảnh thực tế từ khách mua hàng, form chấm sao và bình luận.
  - **Sản phẩm liên quan:** Danh sách gợi ý các mẫu thời trang cùng phân khúc.

---

### 3.5. Trang Giỏ Hàng (Shopping Cart Page)
- **File mã nguồn:** `Views/Cart/Index.cshtml`
- **Khối chức năng & Giao diện:**
  - **Bảng sản phẩm trong giỏ:**
    - Cột sản phẩm: Ảnh nhỏ, tên sản phẩm, biến thể đã chọn (Màu, Size).
    - Cột đơn giá & thành tiền.
    - Cột số lượng: Bộ tăng/giảm AJAX tự động tính lại tổng tiền ngay lập tức.
    - Cột thao tác: Nút thùng rác đỏ xóa sản phẩm kèm modal xác nhận.
  - **Khung tóm tắt đơn hàng (Order Summary Card):**
    - Tiền hàng tạm tính (Subtotal).
    - Phí giao hàng ước tính.
    - **Ô nhập mã giảm giá (Coupon / Voucher):** Nhập mã khuyến mãi, bấm *"Áp dụng"* để nhận chiết khấu trực tiếp vào tổng tiền.
    - Tổng tiền thanh toán cuối cùng (Grand Total) in đậm nổi bật.
    - Nút bấm *"Tiến hành thanh toán"* dẫn sang trang Checkout.

---

### 3.6. Trang Đặt Hàng & Thanh Toán (Checkout Page)
- **File mã nguồn:** `Views/Order/Checkout.cshtml`
- **Khối chức năng & Giao diện:**
  - **Cột thông tin giao hàng:**
    - Form nhập họ tên người nhận, số điện thoại liên lạc, email, địa chỉ chi tiết (Tỉnh/Thành, Quận/Huyện, Số nhà), ghi chú giao hàng.
  - **Cột phương thức thanh toán:**
    - Danh sách lựa chọn dạng thẻ radio card:
      1. *Thanh toán khi nhận hàng (COD)*.
      2. *Ví điện tử MoMo* (Thanh toán qua mã QR hoặc App MoMo).
      3. *Chuyển khoản ngân hàng*.
  - **Cột tóm tắt đơn mua (Sticky Summary):**
    - Giúp khách hàng luôn nắm rõ danh sách sản phẩm, số lượng, voucher và tổng số tiền phải trả trước khi bấm *"Xác nhận đặt hàng"*.

---

### 3.7. Giao Diện Tích Hợp Cổng Thanh Toán MoMo
- **File mã nguồn:** `Views/Payment/MomoQr.cshtml` & `Views/Payment/MomoReturn.cshtml`
- **Khối chức năng & Giao diện:**
  - **Trang Quét QR MoMo (`MomoQr.cshtml`):**
    - Hiển thị mã QR Code MoMo chính chủ từ cổng kết nối `gateway.api/create`.
    - Đồng hồ đếm ngược thời gian hết hạn của phiên thanh toán.
    - Hướng dẫn 3 bước thao tác trên điện thoại.
  - **Trang Kết quả giao dịch (`MomoReturn.cshtml`):**
    - Thẻ trạng thái lớn: Icon tích xanh thành công hoặc dấu chéo đỏ thất bại.
    - Chi tiết giao dịch: Mã đơn hàng, Mã giao dịch MoMo, Số tiền, Thời gian thanh toán.
    - Nút dẫn về xem chi tiết đơn hàng hoặc tiếp tục mua sắm.

---

### 3.8. Phân Hệ Người Dùng & Quản Lý Đơn Mua
- **Xác thực tài khoản:**
  - `Views/Account/Login.cshtml`: Giao diện đăng nhập tinh tế, ghi nhớ đăng nhập (Remember Me).
  - `Views/Account/Register.cshtml`: Giao diện đăng ký thành viên mới kèm kiểm tra tính hợp lệ dữ liệu trực tiếp.
  - `Views/Account/ForgotPassword.cshtml` & `VerifyCode.cshtml`: Luồng khôi phục mật khẩu qua mã bảo mật email.
- **Hồ sơ cá nhân & Đơn hàng của tôi:**
  - `Views/Account/Profile.cshtml`: Cập nhật thông tin cá nhân, số điện thoại, địa chỉ mặc định, đổi mật khẩu.
  - `Views/Order/MyOrders.cshtml`: Bảng quản lý đơn hàng theo tabs trạng thái (*Tất cả, Chờ xử lý, Đang giao, Đã giao, Đã hủy*).
  - `Views/Order/Details.cshtml`: Chi tiết đơn hàng với thanh tiến trình trực quan (Timeline: Đặt hàng > Xác nhận > Đang giao > Hoàn tất).

---

## 4. CHI TIẾT GIAO DIỆN PHÂN HỆ QUẢN TRỊ (ADMIN PANEL UI)

Layout dùng chung: `Views/Shared/_AdminLayout.cshtml` mang phong cách Dark Theme ở Sidebar và Light Theme hiện đại ở vùng nội dung dữ liệu.

```
+--------------------------------------------------------------------------+
|  FASHIONSTORE ADMIN PANEL              Top Bar: [Tìm kiếm] [Admin Profile] |
+-----------------------+--------------------------------------------------+
| - Dashboard           |                                                  |
| - Quản lý Sản phẩm    |              VÙNG NỘI DUNG CHÍNH                 |
| - Quản lý Đơn hàng    |           (Bảng biểu, Biểu đồ thống kê,          |
| - Quản lý Kho hàng    |             Form tạo mới / chỉnh sửa)            |
| - Khuyến mãi & Coupon |                                                  |
| - Đánh giá & Phản hồi |                                                  |
| - Quản lý Khách hàng  |                                                  |
| - Xem Website         |                                                  |
| - Đăng xuất           |                                                  |
+-----------------------+--------------------------------------------------+
```

### 4.1. Bảng Điều Khiển Tổng Quan (Dashboard)
- **File mã nguồn:** `Views/Admin/Dashboard/Index.cshtml`
- **Đặc điểm giao diện:**
  - **4 Thẻ thống kê KPI (Stat Cards):**
    1. *Tổng doanh thu:* Số tiền tích lũy và tỷ lệ tăng trưởng.
    2. *Đơn hàng mới:* Số lượng đơn cần xử lý trong ngày.
    3. *Khách hàng:* Tổng số người dùng đăng ký.
    4. *Cảnh báo tồn kho:* Số mặt hàng chạm ngưỡng tồn thấp.
  - **Biểu đồ doanh số:** Trực quan hóa doanh thu theo ngày/tháng.
  - **Bảng Đơn hàng gần đây:** Danh sách đơn hàng mới nhất với badge trạng thái màu sắc phân biệt.
  - **Bảng Top sản phẩm bán chạy:** Liệt kê các sản phẩm có doanh số cao nhất.

---

### 4.2. Quản Lý Sản Phẩm & Biến Thể (Product Management)
- **File mã nguồn:** `Views/Admin/Product/Index.cshtml`, `Create.cshtml`, `Edit.cshtml`, `Details.cshtml`
- **Đặc điểm giao diện:**
  - **Danh sách sản phẩm:** Bảng phân trang hiển thị ảnh đại diện, tên, danh mục, giá bán, số lượng tồn kho tổng, nút chuyển trạng thái hiển thị (Active/Inactive).
  - **Form Thêm mới / Cập nhật:**
    - Khung nhập thông tin cơ bản, chọn danh mục và thương hiệu.
    - Bộ công cụ tải lên nhiều hình ảnh (Multiple Image Uploader).
    - Trình tạo biến thể sản phẩm (Size & Color Matrix): Thiết lập số lượng tồn và giá riêng cho từng kích cỡ/màu sắc.
    - Trình soạn thảo mô tả phong phú (Rich Text Editor).

---

### 4.3. Quản Lý Đơn Hàng (Order Management)
- **File mã nguồn:** `Views/Admin/Order/Index.cshtml` & `Details.cshtml`
- **Đặc điểm giao diện:**
  - Lọc đơn hàng theo trạng thái (*Chờ xác nhận, Đang chuẩn bị hàng, Đang giao, Đã giao thành công, Đã hủy*), theo khoảng thời gian và theo phương thức thanh toán.
  - Trang chi tiết đơn hàng: Xem danh sách sản phẩm đã mua, địa chỉ nhận hàng, lịch sử thanh toán MoMo/COD, dropdown cập nhật trạng thái đơn hàng và nút xuất/in phiếu giao hàng.

---

### 4.4. Quản Lý Kho Hàng & Cảnh Báo Tồn (Inventory Management)
- **File mã nguồn:** `Views/Admin/Inventory/Index.cshtml`, `Import.cshtml`, `Export.cshtml`, `LowStock.cshtml`
- **Đặc điểm giao diện:**
  - Quản lý số lượng tồn chi tiết theo từng biến thể (SKU, Màu, Size).
  - Giao diện tạo phiếu Nhập kho (`Import.cshtml`) và phiếu Xuất kho (`Export.cshtml`).
  - **Trang Cảnh báo tồn thấp (`LowStock.cshtml`):** Tự động gom nhóm các mặt hàng có số lượng dưới ngưỡng tối thiểu, tô đỏ cảnh báo giúp thủ kho kịp thời nhập hàng.

---

### 4.5. Quản Lý Khuyến Mãi & Mã Giảm Giá (Coupons & Promotions)
- **File mã nguồn:** `Views/Admin/Coupon/Index.cshtml` & `Views/Admin/Promotion/Index.cshtml`
- **Đặc điểm giao diện:**
  - **Mã giảm giá (Coupon):** Quản lý mã Code, hình thức giảm (theo % hoặc số tiền cố định), điều kiện giá trị đơn hàng tối thiểu, giới hạn lượt sử dụng và thời hạn hiệu lực.
  - **Chương trình khuyến mãi (Promotion):** Thiết lập chiến dịch Flash Sale hoặc giảm giá đồng loạt theo danh mục sản phẩm.

---

### 4.6. Kiểm Duyệt Đánh Giá Khách Hàng (Review Moderation)
- **File mã nguồn:** `Views/Admin/Review/Index.cshtml`, `Reports.cshtml`, `Statistics.cshtml`
- **Đặc điểm giao diện:**
  - Duyệt và quản lý phản hồi, bình luận và hình ảnh đánh giá của khách hàng.
  - Tính năng ẩn/xóa bình luận không phù hợp và xử lý các báo cáo vi phạm (`Reports.cshtml`).
  - Trang thống kê đánh giá (`Statistics.cshtml`) theo từng mặt hàng.

---

### 4.7. Quản Lý Người Dùng & Phân Quyền (User Management)
- **File mã nguồn:** `Views/Admin/User/Index.cshtml`, `Edit.cshtml`, `Details.cshtml`
- **Đặc điểm giao diện:**
  - Quản lý danh sách thành viên: Tên, Email, Số điện thoại, Ngày đăng ký.
  - Thiết lập vai trò tài khoản (Admin hoặc Khách hàng thông thường).
  - Thao tác khóa / mở khóa tài khoản người dùng khi cần thiết.

---

## 5. TỔNG KẾT ĐIỂM SÁNG TRẢI NGHIỆM NGƯỜI DÙNG (UX HIGHLIGHTS)

1. **Hiệu ứng trực quan cao cấp (Micro-interactions):** Sản phẩm có hiệu ứng đổi góc nhìn ảnh khi rê chuột, thanh menu cuộn mượt mà, các nút bấm có độ nảy và ánh kim sang trọng.
2. **Luồng mua sắm liền mạch (Seamless Checkout Flow):** Giảm thiểu tối đa số bước từ xem hàng đến chốt đơn; tích hợp thanh toán quét mã MoMo tức thời tiện lợi.
3. **Phân tách phân hệ chuyên biệt:**
   - Phân hệ khách hàng chú trọng tối đa vào tính cảm xúc, hình ảnh thời trang và sự thuận tiện khi mua sắm.
   - Phân hệ quản trị Admin tập trung vào tính trực quan của số liệu thống kê, thao tác quản lý dữ liệu nhanh chóng và an toàn.
