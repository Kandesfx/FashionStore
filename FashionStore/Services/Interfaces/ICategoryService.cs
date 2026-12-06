using FashionStore.Models.Entities;
using System.Collections.Generic;

namespace FashionStore.Services.Interfaces
{
    public interface ICategoryService
    {
        Category GetById(int id);
        IEnumerable<Category> GetAll();
        IEnumerable<Category> GetActiveCategories();
        IEnumerable<Category> GetRootCategories();
        IEnumerable<Category> GetSubCategories(int parentCategoryId);
        void Add(Category category);
        void Update(Category category);
        void Delete(int id);
        int GetProductCount(int categoryId);
    }
}

