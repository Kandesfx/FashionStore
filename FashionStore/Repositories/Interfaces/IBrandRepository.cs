using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IBrandRepository : IRepository<Brand>
    {
        IEnumerable<Brand> GetActiveBrands();
        Brand GetBySlug(string slug);
        bool NameExists(string brandName, int? excludeId = null);
    }
}
