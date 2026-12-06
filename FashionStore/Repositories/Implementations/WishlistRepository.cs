using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class WishlistRepository : Repository<Wishlist>, IWishlistRepository
    {
        public WishlistRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Wishlist> GetByUserId(int userId)
        {
            return _dbSet
                .AsNoTracking()
                .Include(w => w.Product)
                .Where(w => w.UserId == userId && w.Product.IsActive)
                .OrderByDescending(w => w.CreatedDate)
                .ToList();
        }

        public Wishlist GetItem(int userId, int productId)
        {
            return _dbSet.FirstOrDefault(w => w.UserId == userId && w.ProductId == productId);
        }

        public bool Exists(int userId, int productId)
        {
            return _dbSet.Any(w => w.UserId == userId && w.ProductId == productId);
        }

        public int CountByUserId(int userId)
        {
            return _dbSet.Count(w => w.UserId == userId && w.Product.IsActive);
        }
    }
}
