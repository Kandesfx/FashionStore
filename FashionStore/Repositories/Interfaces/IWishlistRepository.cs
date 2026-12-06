using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IWishlistRepository : IRepository<Wishlist>
    {
        IEnumerable<Wishlist> GetByUserId(int userId);
        Wishlist GetItem(int userId, int productId);
        bool Exists(int userId, int productId);
        int CountByUserId(int userId);
    }
}
