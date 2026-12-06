using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;

namespace FashionStore.Services.Implementations
{
    public class WishlistService : IWishlistService
    {
        private readonly IUnitOfWork _unitOfWork;

        public WishlistService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Wishlist> GetUserWishlist(int userId)
        {
            return _unitOfWork.Wishlists.GetByUserId(userId);
        }

        public bool ToggleWishlist(int userId, int productId)
        {
            if (userId <= 0)
                throw new UnauthorizedAccessException("Vui lòng đăng nhập.");

            var existing = _unitOfWork.Wishlists.GetItem(userId, productId);
            if (existing != null)
            {
                _unitOfWork.Wishlists.Remove(existing);
                _unitOfWork.Complete();
                return false; // Đã bỏ yêu thích
            }

            var product = _unitOfWork.Products.GetById(productId);
            if (product == null || !product.IsActive)
                throw new InvalidOperationException("Sản phẩm không tồn tại.");

            _unitOfWork.Wishlists.Add(new Wishlist
            {
                UserId = userId,
                ProductId = productId,
                CreatedDate = DateTime.Now
            });
            _unitOfWork.Complete();
            return true; // Đã thêm vào yêu thích
        }

        public bool IsInWishlist(int userId, int productId)
        {
            if (userId <= 0)
                return false;

            return _unitOfWork.Wishlists.Exists(userId, productId);
        }

        public int GetWishlistCount(int userId)
        {
            if (userId <= 0)
                return 0;

            return _unitOfWork.Wishlists.CountByUserId(userId);
        }
    }
}
