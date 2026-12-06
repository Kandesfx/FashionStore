using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IMaterialService
    {
        Material GetById(int id);
        IEnumerable<Material> GetAll();
        IEnumerable<Material> GetActiveMaterials();
        void Add(Material material);
        void Update(Material material);
        void Delete(int id);
        int GetProductCount(int materialId);
    }
}
