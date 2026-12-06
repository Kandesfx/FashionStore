using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface IAttributeService
    {
        // Sizes
        IEnumerable<Size> GetAllSizes();
        IEnumerable<Size> GetActiveSizes(string sizeGroup = null);
        Size GetSizeById(int id);
        void AddSize(Size size);
        void UpdateSize(Size size);
        void ToggleSizeStatus(int id);

        // Colors
        IEnumerable<Color> GetAllColors();
        IEnumerable<Color> GetActiveColors();
        Color GetColorById(int id);
        void AddColor(Color color);
        void UpdateColor(Color color);
        void ToggleColorStatus(int id);
    }
}
