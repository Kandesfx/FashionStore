using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Repositories.Interfaces
{
    public interface IColorRepository : IRepository<Color>
    {
        IEnumerable<Color> GetActiveColors();
        Color GetByName(string colorName);
    }
}
