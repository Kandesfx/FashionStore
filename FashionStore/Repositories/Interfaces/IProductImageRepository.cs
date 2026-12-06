using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IProductImageRepository : IRepository<ProductImage>
    {
        IEnumerable<ProductImage> GetByProductId(int productId);
    }
}
