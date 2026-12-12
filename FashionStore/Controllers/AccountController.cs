using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web.Mvc;
using Newtonsoft.Json.Linq;
using FashionStore.Filters;
using FashionStore.Models.ViewModels;
using FashionStore.Services.Interfaces;
using FashionStore.Utilities.Security;

namespace FashionStore.Controllers
{
    public class AccountController : Controller
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private readonly IUserService _userService;
        private readonly IOrderService _orderService;
        private readonly IWishlistService _wishlistService;
        private readonly ICartService _cartService;

        public AccountController(IUserService userService, IOrderService orderService, IWishlistService wishlistService, ICartService cartService)
        {
            _userService = userService;
            _orderService = orderService;
            _wishlistService = wishlistService;
            _cartService = cartService;
        }

        private void PopulateProfileStats(int userId)
        {
            var orders = _orderService.GetOrdersByUser(userId).ToList();
            ViewBag.OrderCount = orders.Count;
            ViewBag.TotalSpent = orders.Where(o => o.Status != "Cancelled" && o.Status != "Failed").Sum(o => o.TotalAmount);
            ViewBag.WishlistCount = _wishlistService.GetWishlistCount(userId);
        }

        // GET: Account/Login
        public ActionResult Login(string returnUrl = null)
        {
            if (Session["UserId"] != null)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            ViewBag.ReturnUrl = returnUrl;

            // Chỉ điền sẵn tên đăng nhập đã ghi nhớ (không điền/lưu mật khẩu)
            var rememberedUsername = CookieHelper.GetRememberedUsername(Request);
            if (!string.IsNullOrEmpty(rememberedUsername))
            {
                return View(new LoginViewModel
                {
                    Username = rememberedUsername,
                    RememberMe = true
                });
            }

            return View(new LoginViewModel());
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Kiểm tra khóa tạm thời khi đăng nhập sai nhiều lần
            if (Session["LoginLockoutUntil"] is DateTime lockoutUntil && lockoutUntil > DateTime.Now)
            {
                var remainingMinutes = Math.Max(1, (int)Math.Ceiling((lockoutUntil - DateTime.Now).TotalMinutes));
                ModelState.AddModelError("", $"Bạn đã đăng nhập sai quá nhiều lần. Vui lòng thử lại sau khoảng {remainingMinutes} phút.");
                return View(model);
            }

            try
            {
                if (_userService.Login(model.Username, model.Password))
                {
                    var user = _userService.GetByUsername(model.Username);
                    if (user == null)
                    {
                        ModelState.AddModelError("", "Người dùng không tồn tại");
                        return View(model);
                    }

                    Session["UserId"] = user.Id;
                    Session["Username"] = user.Username;
                    Session["Role"] = user.Role?.RoleName ?? "User";
                    Session["FullName"] = user.FullName;

                    // Reset bộ đếm đăng nhập sai khi thành công
                    Session.Remove("LoginFailedAttempts");
                    Session.Remove("LoginLockoutUntil");

                    bool rememberMe = false;
                    string rememberMeFormValue = Request.Form["RememberMe"];
                    if (!string.IsNullOrEmpty(rememberMeFormValue) && rememberMeFormValue.Contains("true"))
                    {
                        rememberMe = true;
                    }
                    else if (model.RememberMe)
                    {
                        rememberMe = true;
                    }

                    // Chỉ lưu tên đăng nhập, tuyệt đối không lưu mật khẩu
                    CookieHelper.SaveRememberedUsername(Response, Request, model.Username, rememberMe);

                    // Đồng bộ giỏ hàng tạm trong Session (nếu khách đã thêm trước khi đăng nhập) vào CSDL
                    MergeGuestSessionCartToUser(user.Id);

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }

                    return RedirectToAction("Index", "Home");
                }
                else
                {
                    int failedAttempts = Session["LoginFailedAttempts"] != null ? (int)Session["LoginFailedAttempts"] : 0;
                    failedAttempts++;

                    if (failedAttempts >= 5)
                    {
                        Session["LoginLockoutUntil"] = DateTime.Now.AddMinutes(5);
                        Session["LoginFailedAttempts"] = 0;
                        ModelState.AddModelError("", "Bạn đã nhập sai quá 5 lần liên tiếp. Tài khoản tạm khóa trong 5 phút.");
                    }
                    else
                    {
                        Session["LoginFailedAttempts"] = failedAttempts;
                        ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng");
                    }
                }
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }

            return View(model);
        }

        private string GoogleCallbackUrl()
        {
            // CloudFront terminates HTTPS before forwarding the request to IIS.
            var scheme = ConfigurationManager.AppSettings["FashionStore:Production"] == "true"
                ? Uri.UriSchemeHttps
                : Request.Url?.Scheme ?? Uri.UriSchemeHttps;
            return Url.Action("GoogleCallback", "Account", null, scheme);
        }

        // GET: Account/GoogleLogin
        [HttpGet]
        public ActionResult GoogleLogin(string returnUrl = null)
        {
            var clientId = (ConfigurationManager.AppSettings["GoogleAuth:ClientId"] ?? string.Empty).Trim();
            var clientSecret = (ConfigurationManager.AppSettings["GoogleAuth:ClientSecret"] ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(clientId) ||
                string.IsNullOrWhiteSpace(clientSecret) ||
                clientId.StartsWith("YOUR_GOOGLE_", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Chưa cấu hình GoogleAuth:ClientId và GoogleAuth:ClientSecret trong Secrets.config.";
                return RedirectToAction("Login", new { returnUrl });
            }

            var state = Guid.NewGuid().ToString("N");
            Session["GoogleOAuthState"] = state;
            Session["GoogleReturnUrl"] = returnUrl;

            var redirectUri = GoogleCallbackUrl();
            var authUrl = "https://accounts.google.com/o/oauth2/v2/auth"
                + "?client_id=" + Uri.EscapeDataString(clientId)
                + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                + "&response_type=code"
                + "&scope=" + Uri.EscapeDataString("openid email profile")
                + "&state=" + Uri.EscapeDataString(state)
                + "&prompt=select_account";

            return Redirect(authUrl);
        }

        // GET: Account/GoogleCallback
        [HttpGet]
        public async Task<ActionResult> GoogleCallback(string code = null, string state = null, string error = null)
        {
            var returnUrl = Session["GoogleReturnUrl"] as string;
            Session.Remove("GoogleReturnUrl");

            if (!string.IsNullOrWhiteSpace(error))
            {
                TempData["ErrorMessage"] = "Đăng nhập Google đã bị hủy hoặc không thành công.";
                return RedirectToAction("Login", new { returnUrl });
            }

            var expectedState = Session["GoogleOAuthState"] as string;
            Session.Remove("GoogleOAuthState");

            if (string.IsNullOrWhiteSpace(code) ||
                string.IsNullOrWhiteSpace(expectedState) ||
                !string.Equals(expectedState, state, StringComparison.Ordinal))
            {
                TempData["ErrorMessage"] = "Phiên xác thực Google không hợp lệ hoặc đã hết hạn. Vui lòng thử lại.";
                return RedirectToAction("Login", new { returnUrl });
            }

            var clientId = (ConfigurationManager.AppSettings["GoogleAuth:ClientId"] ?? string.Empty).Trim();
            var clientSecret = (ConfigurationManager.AppSettings["GoogleAuth:ClientSecret"] ?? string.Empty).Trim();
            var redirectUri = GoogleCallbackUrl();

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                var tokenContent = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("code", code),
                    new KeyValuePair<string, string>("client_id", clientId),
                    new KeyValuePair<string, string>("client_secret", clientSecret),
                    new KeyValuePair<string, string>("redirect_uri", redirectUri),
                    new KeyValuePair<string, string>("grant_type", "authorization_code")
                });

                var tokenResponse = await _httpClient.PostAsync("https://oauth2.googleapis.com/token", tokenContent);
                var tokenJson = await tokenResponse.Content.ReadAsStringAsync();
                if (!tokenResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Không thể xác thực mã đăng nhập với Google.";
                    return RedirectToAction("Login", new { returnUrl });
                }

                var tokenObj = JObject.Parse(tokenJson);
                var accessToken = tokenObj["access_token"]?.ToString();
                if (string.IsNullOrWhiteSpace(accessToken))
                {
                    TempData["ErrorMessage"] = "Google không cấp access_token hợp lệ.";
                    return RedirectToAction("Login", new { returnUrl });
                }

                using (var userReq = new HttpRequestMessage(HttpMethod.Get, "https://openidconnect.googleapis.com/v1/userinfo"))
                {
                    userReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                    var userResponse = await _httpClient.SendAsync(userReq);
                    var userJson = await userResponse.Content.ReadAsStringAsync();
                    if (!userResponse.IsSuccessStatusCode)
                    {
                        TempData["ErrorMessage"] = "Không thể lấy thông tin tài khoản từ Google.";
                        return RedirectToAction("Login", new { returnUrl });
                    }

                    var profile = JObject.Parse(userJson);
                    var email = profile["email"]?.ToString();
                    var fullName = profile["name"]?.ToString();

                    var user = _userService.LoginOrRegisterWithGoogle(email, fullName);
                    if (user == null)
                    {
                        TempData["ErrorMessage"] = "Không thể khởi tạo tài khoản từ Google.";
                        return RedirectToAction("Login", new { returnUrl });
                    }

                    Session["UserId"] = user.Id;
                    Session["Username"] = user.Username;
                    Session["Role"] = user.Role?.RoleName ?? "User";
                    Session["FullName"] = user.FullName;

                    Session.Remove("LoginFailedAttempts");
                    Session.Remove("LoginLockoutUntil");

                    MergeGuestSessionCartToUser(user.Id);

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }

                    return RedirectToAction("Index", "Home");
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi đăng nhập Google: " + ex.Message;
                return RedirectToAction("Login", new { returnUrl });
            }
        }

        // GET: Account/Register
        public ActionResult Register()
        {
            if (Session["UserId"] != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            // Thêm tất cả lỗi validation vào summary (bao gồm lỗi Compare Password)
            bool hasValidationErrors = !ModelState.IsValid;
            
            if (hasValidationErrors)
            {
                // Thu thập tất cả lỗi property-level trước (tránh modify collection trong khi iterate)
                var errorsToAdd = new System.Collections.Generic.List<string>();
                foreach (var key in ModelState.Keys.ToList()) // ToList() để tạo bản sao
                {
                    if (!string.IsNullOrEmpty(key)) // Bỏ qua key rỗng (đã là summary)
                    {
                        var errors = ModelState[key].Errors;
                        foreach (var error in errors)
                        {
                            // Thu thập lỗi để thêm vào summary sau
                            errorsToAdd.Add(error.ErrorMessage);
                        }
                    }
                }
                
                // Thêm tất cả lỗi vào summary (key rỗng) để hiển thị trong validation summary
                foreach (var errorMsg in errorsToAdd)
                {
                    ModelState.AddModelError("", errorMsg);
                }
            }

            // Validate username uniqueness - Tên tài khoản phải là duy nhất
            bool hasErrors = hasValidationErrors;
            
            if (!string.IsNullOrWhiteSpace(model.Username))
            {
                var existingUserByUsername = _userService.GetByUsername(model.Username);
                if (existingUserByUsername != null)
                {
                    var errorMsg = "Tên đăng nhập này đã tồn tại trong hệ thống. Vui lòng chọn tên khác.";
                    ModelState.AddModelError("Username", errorMsg);
                    ModelState.AddModelError("", errorMsg); // Thêm vào summary
                    hasErrors = true;
                }
            }

            // Validate email uniqueness - Email phải là duy nhất, mỗi email chỉ được đăng ký 1 tài khoản
            if (!string.IsNullOrWhiteSpace(model.Email))
            {
                var existingUserByEmail = _userService.GetByEmail(model.Email);
                if (existingUserByEmail != null)
                {
                    var errorMsg = "Email này đã được sử dụng để đăng ký tài khoản. Vui lòng sử dụng email khác hoặc đăng nhập nếu đã có tài khoản.";
                    ModelState.AddModelError("Email", errorMsg);
                    ModelState.AddModelError("", errorMsg); // Thêm vào summary
                    hasErrors = true;
                }
            }

            // Nếu có lỗi (validation hoặc uniqueness), return để hiển thị tất cả lỗi cùng lúc
            if (hasErrors)
            {
                return View(model);
            }

            try
            {
                _userService.Register(model);
                
                // Auto login after registration
                var user = _userService.GetByUsername(model.Username);
                if (user != null)
                {
                    Session["UserId"] = user.Id;
                    Session["Username"] = user.Username;
                    Session["Role"] = user.Role?.RoleName ?? "User";
                    Session["FullName"] = user.FullName;
                }

                return RedirectToAction("Index", "Home");
            }
            catch (InvalidOperationException ex)
            {
                // Handle specific validation errors from UserService
                if (ex.Message.Contains("Tên đăng nhập"))
                {
                    ModelState.AddModelError("Username", ex.Message);
                    ModelState.AddModelError("", ex.Message); // Thêm vào summary
                }
                else if (ex.Message.Contains("Email"))
                {
                    ModelState.AddModelError("Email", ex.Message);
                    ModelState.AddModelError("", ex.Message); // Thêm vào summary
                }
                else
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }

            return View(model);
        }

        // GET: Account/Logout
        public ActionResult Logout()
        {
            CookieHelper.RemoveLoginCookie(Response);
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Profile
        [AuthorizeRole("User", "Admin")]
        public ActionResult UserProfile()
        {
            var userId = (int)Session["UserId"];
            var user = _userService.GetById(userId);
            
            var model = new UserProfileViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Phone = user.Phone,
                Address = user.Address,
                Email = user.Email
            };

            PopulateProfileStats(userId);
            return View(model);
        }

        // POST: Account/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRole("User", "Admin")]
        public ActionResult UserProfile(UserProfileViewModel model)
        {
            var userId = (int)Session["UserId"];
            if (!ModelState.IsValid)
            {
                PopulateProfileStats(userId);
                return View(model);
            }

            try
            {
                _userService.UpdateProfile(userId, model);
                
                // Update session
                var user = _userService.GetById(userId);
                Session["FullName"] = user.FullName;

                ViewBag.SuccessMessage = "Cập nhật thông tin thành công";
            }
            catch (System.Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
            }

            PopulateProfileStats(userId);
            return View(model);
        }

        // GET: Account/ChangePassword
        [AuthorizeRole("User", "Admin")]
        public ActionResult ChangePassword()
        {
            return View();
        }

        // POST: Account/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AuthorizeRole("User", "Admin")]
        public ActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var userId = (int)Session["UserId"];
                _userService.ChangePassword(userId, model.OldPassword, model.NewPassword);
                ViewBag.SuccessMessage = "Đổi mật khẩu thành công";

                // Sau khi đổi mật khẩu thành công, xóa thông tin mật khẩu khỏi Model để tránh hiển thị lại
                ModelState.Clear();
                return View(new ChangePasswordViewModel());
            }
            catch (InvalidOperationException)
            {
                ModelState.AddModelError("", "Đổi mật khẩu không hợp lệ.");
            }
            catch (System.Exception)
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi. Vui lòng thử lại sau.");
            }

            return View(model);
        }

        // GET: Account/ForgotPassword
        public ActionResult ForgotPassword()
        {
            if (Session["UserId"] != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        // POST: Account/ForgotPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                // Kiểm tra email có tồn tại trong hệ thống không
                var user = _userService.GetByEmail(model.Email);
                if (user == null)
                {
                    ModelState.AddModelError("", "Email này chưa được đăng ký trong hệ thống. Vui lòng kiểm tra lại.");
                    return View(model);
                }

                // Generate reset token và gửi email
                var resetCode = _userService.GenerateResetToken(model.Email);
                
                // Store in session for verification
                Session["ResetCode"] = resetCode;
                Session["ResetEmail"] = model.Email;
                Session["ResetCodeExpiry"] = DateTime.Now.AddMinutes(10); // 10 minutes expiry
                Session["ResetCodeAttempts"] = 0;
                Session["LastResendCodeTime"] = DateTime.Now;

                // Không hiển thị mã OTP trên màn hình (đã gửi qua email)
                TempData["SuccessMessage"] = "Mã xác nhận đã được gửi đến email của bạn. Vui lòng kiểm tra hộp thư.";

                return RedirectToAction("VerifyCode", new { email = model.Email });
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (System.Exception)
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi khi gửi email. Vui lòng thử lại sau.");
            }

            return View(model);
        }

        // GET: Account/VerifyCode
        public ActionResult VerifyCode(string email)
        {
            if (Session["ResetCode"] == null || Session["ResetEmail"] == null)
            {
                return RedirectToAction("ForgotPassword");
            }

            if (Session["ResetEmail"].ToString() != email)
            {
                return RedirectToAction("ForgotPassword");
            }

            var model = new VerifyCodeViewModel
            {
                Email = email
            };

            return View(model);
        }

        // POST: Account/VerifyCode
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult VerifyCode(VerifyCodeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Check if code exists in session
            if (Session["ResetCode"] == null || Session["ResetEmail"] == null)
            {
                ModelState.AddModelError("", "Mã xác nhận đã hết hạn. Vui lòng thử lại.");
                return View(model);
            }

            // Check expiry
            if (Session["ResetCodeExpiry"] != null && (DateTime)Session["ResetCodeExpiry"] < DateTime.Now)
            {
                Session.Remove("ResetCode");
                Session.Remove("ResetEmail");
                Session.Remove("ResetCodeExpiry");
                ModelState.AddModelError("", "Mã xác nhận đã hết hạn. Vui lòng thử lại.");
                return View(model);
            }

            // Verify code
            var storedCode = Session["ResetCode"].ToString();
            var storedEmail = Session["ResetEmail"].ToString();

            if (storedCode != model.Code || storedEmail != model.Email)
            {
                int attempts = Session["ResetCodeAttempts"] != null ? (int)Session["ResetCodeAttempts"] : 0;
                attempts++;
                if (attempts >= 5)
                {
                    Session.Remove("ResetCode");
                    Session.Remove("ResetEmail");
                    Session.Remove("ResetCodeExpiry");
                    Session.Remove("ResetCodeAttempts");
                    ModelState.AddModelError("", "Bạn đã nhập sai mã OTP quá 5 lần. Vui lòng yêu cầu gửi lại mã mới.");
                }
                else
                {
                    Session["ResetCodeAttempts"] = attempts;
                    ModelState.AddModelError("", $"Mã xác nhận không đúng (còn {5 - attempts} lần thử).");
                }
                return View(model);
            }

            // Vô hiệu hóa mã OTP ngay sau khi xác thực thành công
            Session.Remove("ResetCode");
            Session.Remove("ResetCodeAttempts");

            // Code verified - create token and redirect to reset password
            var token = Guid.NewGuid().ToString();
            Session["ResetToken"] = token;
            Session["ResetTokenEmail"] = model.Email;

            return RedirectToAction("ResetPassword", new { email = model.Email, token = token });
        }

        // GET: Account/ResetPassword
        public ActionResult ResetPassword(string email, string token)
        {
            if (Session["ResetToken"] == null || Session["ResetTokenEmail"] == null)
            {
                return RedirectToAction("ForgotPassword");
            }

            if (Session["ResetToken"].ToString() != token || Session["ResetTokenEmail"].ToString() != email)
            {
                return RedirectToAction("ForgotPassword");
            }

            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model);
        }

        // POST: Account/ResetPassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Verify token
            if (Session["ResetToken"] == null || Session["ResetTokenEmail"] == null)
            {
                ModelState.AddModelError("", "Phiên làm việc đã hết hạn. Vui lòng thử lại.");
                return View(model);
            }

            if (Session["ResetToken"].ToString() != model.Token || Session["ResetTokenEmail"].ToString() != model.Email)
            {
                ModelState.AddModelError("", "Token không hợp lệ. Vui lòng thử lại.");
                return View(model);
            }

            try
            {
                // Reset password
                _userService.ResetPasswordByToken(model.Email, model.Token, model.NewPassword);

                // Clear session
                Session.Remove("ResetCode");
                Session.Remove("ResetEmail");
                Session.Remove("ResetCodeExpiry");
                Session.Remove("ResetToken");
                Session.Remove("ResetTokenEmail");

                TempData["SuccessMessage"] = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập với mật khẩu mới.";
                return RedirectToAction("Login");
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
            }
            catch (System.Exception)
            {
                ModelState.AddModelError("", "Đã xảy ra lỗi. Vui lòng thử lại sau.");
            }

            return View(model);
        }

        // POST: Account/ResendCode
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ResendCode(ResendCodeViewModel model)
        {
            try
            {
                if (string.IsNullOrEmpty(model?.Email))
                {
                    return Json(new { success = false, message = "Email không được để trống" });
                }

                if (Session["LastResendCodeTime"] is DateTime lastSent)
                {
                    var elapsed = (DateTime.Now - lastSent).TotalSeconds;
                    if (elapsed < 60)
                    {
                        var waitSeconds = Math.Max(1, (int)Math.Ceiling(60 - elapsed));
                        return Json(new { success = false, message = $"Vui lòng đợi {waitSeconds} giây trước khi yêu cầu gửi lại mã." });
                    }
                }

                // Kiểm tra email có tồn tại không
                var user = _userService.GetByEmail(model.Email);
                if (user == null)
                {
                    return Json(new { success = false, message = "Email này chưa được đăng ký trong hệ thống." });
                }

                var resetCode = _userService.GenerateResetToken(model.Email);

                Session["ResetCode"] = resetCode;
                Session["ResetEmail"] = model.Email;
                Session["ResetCodeExpiry"] = DateTime.Now.AddMinutes(10);
                Session["ResetCodeAttempts"] = 0;
                Session["LastResendCodeTime"] = DateTime.Now;

                return Json(new { success = true, message = "Mã xác nhận mới đã được gửi đến email của bạn!" });
            }
            catch (System.Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private void MergeGuestSessionCartToUser(int userId)
        {
            var guestItems = Session[CartController.GuestCartSessionKey] as System.Collections.Generic.List<CartItemViewModel>;
            if (guestItems == null || !guestItems.Any())
            {
                return;
            }

            foreach (var item in guestItems)
            {
                try
                {
                    _cartService.AddToCart(userId, item.ProductId, item.Quantity, item.ProductVariantId);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Merge guest cart item #{item.ProductId} skipped: {ex.Message}");
                }
            }

            Session.Remove(CartController.GuestCartSessionKey);
        }
    }
}

