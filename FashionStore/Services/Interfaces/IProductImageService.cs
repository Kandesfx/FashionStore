using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IProductImageService
    {
        IEnumerable<ProductImage> GetByProductId(int productId);
        void ReplaceImages(int productId, IEnumerable<ProductImage> images);
    }
}
