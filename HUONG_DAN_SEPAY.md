# Hướng dẫn cấu hình & kiểm thử thanh toán SePay (VietQR + Webhook)

## 1. Cấu hình thông tin tại máy local (`Secrets.config`)

Thông tin nhạy cảm (SMTP Email, tài khoản ngân hàng nhận tiền, Webhook API Key) đã được tách khỏi `Web.config` sang tệp `FashionStore/Secrets.config` (tệp này đã được `.gitignore` bỏ qua).

Mở tệp `FashionStore/Secrets.config` (hoặc copy từ `FashionStore/Secrets.config.example`) và điền các giá trị thật của bạn:

```xml
<?xml version="1.0" encoding="utf-8"?>
<appSettings>
  <!-- Email Configuration (Gmail App Password) -->
  <add key="SmtpUsername" value="your-email@gmail.com" />
  <add key="SmtpPassword" value="your-new-gmail-app-password" />
  <add key="FromEmail" value="your-email@gmail.com" />

  <!-- SePay VietQR & Webhook Configuration -->
  <add key="SePay:BankCode" value="MB" />
  <add key="SePay:AccountNumber" value="0123456789" />
  <add key="SePay:AccountName" value="NGUYEN VAN A" />
  <add key="SePay:OrderPrefix" value="FS" />
  <add key="SePay:WebhookApiKey" value="YOUR_SEPAY_WEBHOOK_API_KEY" />
</appSettings>
```

> Lưu ý: `SePay:BankCode` sử dụng mã ngắn/alias theo chuẩn VietQR của SePay (ví dụ: `MB`, `VCB`, `Vietcombank`, `TCB`, `Techcombank`, `ACB`, `BIDV`, `VPBank`...).

---

## 2. Cấu hình Webhook trên trang quản trị SePay

1. Đăng nhập trang quản trị SePay (`my.sepay.vn`) và liên kết tài khoản ngân hàng.
2. Vào mục **Tích hợp / Webhooks → Thêm Webhook**:
   - **URL nhận Webhook:** `https://<ten-mien-hoac-ngrok>/Payment/SePayWebhook`
   - **Sự kiện:** Chỉ nhận tiền vào (**Có tiền vào**)
   - **Kiểu xác thực:** **API Key** (SePay sẽ gửi header `Authorization: Apikey <KEY>`)
   - **API Key:** Nhập đúng chuỗi bạn đã đặt ở `SePay:WebhookApiKey` trong `Secrets.config`.
3. Ở phần **Cấu hình nhận diện mã thanh toán** trên SePay (nếu bật): đặt tiền tố là **`FS`** (khớp với `SePay:OrderPrefix`). Hệ thống cũng hỗ trợ tự tách mã `FS{OrderId}` trực tiếp từ trường `content`.

---

## 3. Chạy thử Webhook cục bộ (Local Test)

Khi chạy dưới `localhost`, bạn có thể dùng `ngrok` trỏ về cổng IIS Express hoặc test nhanh bằng PowerShell `Invoke-RestMethod` sau khi tạo một đơn hàng chọn **SePay** (ví dụ đơn hàng `#15`, tổng tiền `350000`):

```powershell
$headers = @{
    "Authorization" = "Apikey YOUR_SEPAY_WEBHOOK_API_KEY"
    "Content-Type"  = "application/json"
}

$body = @{
    id              = 990001
    gateway         = "MBBank"
    transactionDate = (Get-Date -Format "yyyy-MM-dd HH:mm:ss")
    accountNumber   = "0123456789"
    subAccount      = ""
    code            = "FS15"
    content         = "FS15 thanh toan don hang"
    transferType    = "in"
    description     = "KHACH HANG CHUYEN KHOAN"
    transferAmount  = 350000
    accumulated     = 1000000
    referenceCode   = "FT2612060001"
} | ConvertTo-Json

Invoke-RestMethod -Uri "https://localhost:44330/Payment/SePayWebhook" -Method Post -Headers $headers -Body $body
```

- Khi thành công: Webhook trả `{ "success": true }`, bảng `Payment` ghi nhận giao dịch với `TransactionId = "990001"`, đơn hàng chuyển sang trạng thái `Paid`, giỏ hàng được làm trống và trang quét QR của khách hàng tự động chuyển sang trang xác nhận đơn hàng.
- Nếu gửi lại cùng `id = 990001`: hệ thống nhận diện idempotent và không ghi trùng bản ghi `Payment`.
