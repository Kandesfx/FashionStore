using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IMaterialRepository : IRepository<Material>
    {
        IEnumerable<Material> GetActiveMaterials();
        bool NameExists(string materialName, int? excludeId = null);
    }
}
