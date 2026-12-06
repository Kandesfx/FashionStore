using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IWishlistService
    {
        IEnumerable<Wishlist> GetUserWishlist(int userId);
        bool ToggleWishlist(int userId, int productId);
        bool IsInWishlist(int userId, int productId);
        int GetWishlistCount(int userId);
    }
}
