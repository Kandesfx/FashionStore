using System;
using System.Web;

namespace FashionStore.Utilities.Security
{
    public class CookieHelper
    {
        private const string RememberUsernameCookieName = "remember_username";

        /// <summary>
        /// Lưu tên đăng nhập vào cookie (tuyệt đối không lưu mật khẩu vào cookie)
        /// </summary>
        public static void SaveRememberedUsername(HttpResponseBase response, HttpRequestBase request, string username, bool rememberMe)
        {
            if (response == null)
                return;

            // Luôn dọn sạch các cookie lưu mật khẩu kiểu cũ nếu còn tồn tại
            ExpireLegacyPasswordCookies(response);

            if (rememberMe && !string.IsNullOrWhiteSpace(username))
            {
                var cookie = new HttpCookie(RememberUsernameCookieName)
                {
                    Value = HttpUtility.UrlEncode(username.Trim()),
                    Expires = DateTime.Now.AddDays(30),
                    HttpOnly = true,
                    Secure = request != null && request.IsSecureConnection,
                    Path = "/",
                    SameSite = SameSiteMode.Lax
                };
                response.Cookies.Add(cookie);
            }
            else
            {
                ExpireCookie(response, RememberUsernameCookieName);
            }
        }

        /// <summary>
        /// Đọc tên đăng nhập đã ghi nhớ từ cookie
        /// </summary>
        public static string GetRememberedUsername(HttpRequestBase request)
        {
            if (request == null || request.Cookies == null)
                return null;

            var cookie = request.Cookies[RememberUsernameCookieName];
            if (cookie == null || string.IsNullOrWhiteSpace(cookie.Value))
                return null;

            return HttpUtility.UrlDecode(cookie.Value).Trim();
        }

        /// <summary>
        /// Xóa toàn bộ cookie ghi nhớ đăng nhập khi đăng xuất
        /// </summary>
        public static void RemoveLoginCookie(HttpResponseBase response)
        {
            if (response == null)
                return;

            ExpireCookie(response, RememberUsernameCookieName);
            ExpireLegacyPasswordCookies(response);
        }

        private static void ExpireLegacyPasswordCookies(HttpResponseBase response)
        {
            ExpireCookie(response, "remember_accounts");
            ExpireCookie(response, "remember_password");
        }

        private static void ExpireCookie(HttpResponseBase response, string name)
        {
            var expired = new HttpCookie(name)
            {
                Value = string.Empty,
                Expires = DateTime.Now.AddDays(-1),
                HttpOnly = true,
                Path = "/"
            };
            response.Cookies.Add(expired);
        }
    }
}
