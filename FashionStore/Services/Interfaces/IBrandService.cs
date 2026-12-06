using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IBrandService
    {
        Brand GetById(int id);
        Brand GetBySlug(string slug);
        IEnumerable<Brand> GetAll();
        IEnumerable<Brand> GetActiveBrands();
        void Add(Brand brand);
        void Update(Brand brand);
        void Delete(int id);
        int GetProductCount(int brandId);
    }
}
