using FashionStore.Models.Entities;
using FashionStore.Models.ViewModels;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using FashionStore.Utilities.Security;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace FashionStore.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRoleRepository _roleRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IEmailService _emailService;

        public UserService(IUserRepository userRepository, IRoleRepository roleRepository, IUnitOfWork unitOfWork, IEmailService emailService)
        {
            _userRepository = userRepository;
            _roleRepository = roleRepository;
            _unitOfWork = unitOfWork;
            _emailService = emailService;
        }

        public User GetById(int id)
        {
            return _userRepository.GetById(id);
        }

        public User GetByUsername(string username)
        {
            return _userRepository.GetByUsername(username);
        }

        public User GetByEmail(string email)
        {
            return _userRepository.GetByEmail(email);
        }

        public IEnumerable<User> GetAll()
        {
            return _userRepository.Query(asNoTracking: true).Include(u => u.Role).ToList();
        }

        public void Register(RegisterViewModel model)
        {
            if (model == null)
                throw new ArgumentNullException(nameof(model));

            // Check if username exists - Tên tài khoản phải là duy nhất
            if (GetByUsername(model.Username) != null)
                throw new InvalidOperationException("Tên đăng nhập này đã tồn tại trong hệ thống. Vui lòng chọn tên khác.");

            // Check if email exists - Email phải là duy nhất, mỗi email chỉ được đăng ký 1 tài khoản
            if (GetByEmail(model.Email) != null)
                throw new InvalidOperationException("Email này đã được sử dụng để đăng ký tài khoản. Vui lòng sử dụng email khác hoặc đăng nhập nếu đã có tài khoản.");

            // Get User role (RoleId = 2)
            var userRole = _roleRepository.SingleOrDefault(r => r.RoleName == "User");
            if (userRole == null)
                throw new InvalidOperationException("Không tìm thấy role User");

            var user = new User
            {
                Username = model.Username,
                Email = model.Email,
                PasswordHash = PasswordHasher.HashPassword(model.Password),
                FullName = model.FullName,
                Phone = model.Phone,
                Address = model.Address,
                RoleId = userRole.Id,
                CreatedDate = DateTime.Now,
                IsActive = true
            };

            _userRepository.Add(user);
            _unitOfWork.Complete();
        }

        public bool Login(string username, string password)
        {
            var user = GetByUsername(username);
            if (user == null || !user.IsActive)
                return false;

            return PasswordHasher.VerifyPassword(password, user.PasswordHash);
        }

        public void UpdateProfile(int userId, UserProfileViewModel model)
        {
            var user = GetById(userId);
            if (user == null)
                throw new InvalidOperationException("Người dùng không tồn tại");

            if (!string.IsNullOrWhiteSpace(model.Email))
            {
                var existingByEmail = GetByEmail(model.Email);
                if (existingByEmail != null && existingByEmail.Id != userId)
                    throw new InvalidOperationException("Email này đã được sử dụng bởi tài khoản khác.");
            }

            user.FullName = model.FullName;
            user.Phone = model.Phone;
            user.Address = model.Address;
            user.Email = model.Email;

            _userRepository.Update(user);
            _unitOfWork.Complete();
        }

        public void ChangePassword(int userId, string oldPassword, string newPassword)
        {
            var user = GetById(userId);
            if (user == null)
                throw new InvalidOperationException("Người dùng không tồn tại");

            if (!PasswordHasher.VerifyPassword(oldPassword, user.PasswordHash))
                throw new InvalidOperationException("Mật khẩu cũ không đúng");

            user.PasswordHash = PasswordHasher.HashPassword(newPassword);
            _userRepository.Update(user);
            _unitOfWork.Complete();
        }

        public bool ValidateUser(string username, string password)
        {
            return Login(username, password);
        }

        public void Add(User user)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            if (user.Id == 0)
            {
                _userRepository.Add(user);
            }
            else
            {
                _userRepository.Update(user);
            }
            _unitOfWork.Complete();
        }

        public string GenerateResetToken(string email)
        {
            var user = GetByEmail(email);
            if (user == null)
                throw new InvalidOperationException("Email không tồn tại trong hệ thống");

            // Sinh mã OTP 6 chữ số bằng cryptographic RNG
            var code = GenerateSecureOtp6Digits();

            try
            {
                _emailService.SendPasswordResetCode(email, code);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Không thể gửi email: {ex.Message}");
                throw new InvalidOperationException("Không thể gửi email xác nhận. Vui lòng kiểm tra cấu hình SMTP hoặc thử lại sau.", ex);
            }

            return code;
        }

        private static string GenerateSecureOtp6Digits()
        {
            using (var rng = RandomNumberGenerator.Create())
            {
                var bytes = new byte[4];
                int value;
                const int maxValid = (int.MaxValue / 900000) * 900000;
                do
                {
                    rng.GetBytes(bytes);
                    value = BitConverter.ToInt32(bytes, 0) & int.MaxValue;
                } while (value >= maxValid);

                return (100000 + (value % 900000)).ToString();
            }
        }

        public bool VerifyResetToken(string email, string token)
        {
            // Token verification will be handled in controller using Session
            // This method is kept for consistency
            var user = GetByEmail(email);
            return user != null;
        }

        public void ResetPasswordByToken(string email, string token, string newPassword)
        {
            var user = GetByEmail(email);
            if (user == null)
                throw new InvalidOperationException("Email không tồn tại trong hệ thống");

            // Token verification should be done in controller before calling this
            user.PasswordHash = PasswordHasher.HashPassword(newPassword);
            _userRepository.Update(user);
            _unitOfWork.Complete();
        }

        public User LoginOrRegisterWithGoogle(string email, string fullName)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Google không trả về địa chỉ email hợp lệ.", nameof(email));

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var existing = GetByEmail(normalizedEmail);
            if (existing != null)
            {
                if (!existing.IsActive)
                    throw new InvalidOperationException("Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");

                if (string.IsNullOrWhiteSpace(existing.FullName) && !string.IsNullOrWhiteSpace(fullName))
                {
                    existing.FullName = fullName.Trim();
                }
                existing.LastLoginDate = DateTime.Now;
                existing.UpdatedDate = DateTime.Now;
                _userRepository.Update(existing);
                _unitOfWork.Complete();

                return GetByUsername(existing.Username);
            }

            var userRole = _roleRepository.SingleOrDefault(r => r.RoleName == "User");
            if (userRole == null)
                throw new InvalidOperationException("Không tìm thấy vai trò User trong hệ thống.");

            var localPart = normalizedEmail.Split('@')[0];
            var baseUsername = Regex.Replace(localPart, @"[^a-zA-Z0-9_]", "");
            if (baseUsername.Length < 3)
            {
                baseUsername = "user_" + baseUsername;
            }
            if (baseUsername.Length > 40)
            {
                baseUsername = baseUsername.Substring(0, 40);
            }

            var candidateUsername = baseUsername;
            int suffix = 1;
            while (GetByUsername(candidateUsername) != null)
            {
                candidateUsername = $"{baseUsername}{suffix}";
                suffix++;
            }

            var randomPasswordBytes = new byte[24];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomPasswordBytes);
            }
            var randomPassword = Convert.ToBase64String(randomPasswordBytes);

            var newUser = new User
            {
                Username = candidateUsername,
                Email = normalizedEmail,
                PasswordHash = PasswordHasher.HashPassword(randomPassword),
                FullName = string.IsNullOrWhiteSpace(fullName) ? candidateUsername : fullName.Trim(),
                RoleId = userRole.Id,
                ConversionChannel = "Google",
                CreatedDate = DateTime.Now,
                LastLoginDate = DateTime.Now,
                IsActive = true
            };

            _userRepository.Add(newUser);
            _unitOfWork.Complete();

            return GetByUsername(newUser.Username);
        }
    }
}
