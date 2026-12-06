using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface ISizeRepository : IRepository<Size>
    {
        IEnumerable<Size> GetActiveSizes(string sizeGroup = null);
        Size GetByCodeAndGroup(string sizeCode, string sizeGroup);
    }
}
