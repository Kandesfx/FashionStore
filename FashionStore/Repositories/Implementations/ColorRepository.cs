using FashionStore.Data;
using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Repositories.Implementations
{
    public class ColorRepository : Repository<Color>, IColorRepository
    {
        public ColorRepository(ApplicationDbContext context) : base(context)
        {
        }

        public IEnumerable<Color> GetActiveColors()
        {
            return _dbSet
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.ColorName)
                .ToList();
        }

        public Color GetByName(string colorName)
        {
            if (string.IsNullOrWhiteSpace(colorName))
                return null;

            var name = colorName.Trim().ToLower();
            return _dbSet.FirstOrDefault(c => c.ColorName.ToLower() == name);
        }
    }
}
