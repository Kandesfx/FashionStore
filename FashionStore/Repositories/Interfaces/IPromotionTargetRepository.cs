using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IPromotionTargetRepository : IRepository<PromotionTarget>
    {
        IEnumerable<PromotionTarget> GetByPromotionId(int promotionId);
    }
}
