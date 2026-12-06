using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class PromotionTargetRepository : Repository<PromotionTarget>, IPromotionTargetRepository
    {
        public PromotionTargetRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<PromotionTarget> GetByPromotionId(int promotionId)
        {
            return _dbSet
                .AsNoTracking()
                .Where(pt => pt.PromotionId == promotionId)
                .ToList();
        }
    }
}
