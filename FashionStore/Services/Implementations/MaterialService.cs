using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class MaterialService : IMaterialService
    {
        private readonly IUnitOfWork _unitOfWork;

        public MaterialService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Material GetById(int id)
        {
            return _unitOfWork.Materials.GetById(id);
        }

        public IEnumerable<Material> GetAll()
        {
            return _unitOfWork.Materials.Query(asNoTracking: true)
                .OrderBy(m => m.MaterialName)
                .ToList();
        }

        public IEnumerable<Material> GetActiveMaterials()
        {
            return _unitOfWork.Materials.GetActiveMaterials();
        }

        public void Add(Material material)
        {
            if (material == null)
                throw new ArgumentNullException(nameof(material));

            if (string.IsNullOrWhiteSpace(material.MaterialName))
                throw new ArgumentException("Tên chất liệu không được để trống.");

            material.MaterialName = material.MaterialName.Trim();
            if (_unitOfWork.Materials.NameExists(material.MaterialName))
                throw new InvalidOperationException("Chất liệu này đã tồn tại.");

            material.CreatedDate = DateTime.Now;
            _unitOfWork.Materials.Add(material);
            _unitOfWork.Complete();
        }

        public void Update(Material material)
        {
            if (material == null)
                throw new ArgumentNullException(nameof(material));

            var existing = _unitOfWork.Materials.GetById(material.Id);
            if (existing == null)
                throw new InvalidOperationException("Chất liệu không tồn tại.");

            if (string.IsNullOrWhiteSpace(material.MaterialName))
                throw new ArgumentException("Tên chất liệu không được để trống.");

            var trimmedName = material.MaterialName.Trim();
            if (_unitOfWork.Materials.NameExists(trimmedName, material.Id))
                throw new InvalidOperationException("Tên chất liệu đã được sử dụng.");

            existing.MaterialName = trimmedName;
            existing.Description = material.Description;
            existing.IsActive = material.IsActive;

            _unitOfWork.Materials.Update(existing);
            _unitOfWork.Complete();
        }

        public void Delete(int id)
        {
            var existing = _unitOfWork.Materials.GetById(id);
            if (existing == null)
                throw new InvalidOperationException("Chất liệu không tồn tại.");

            if (GetProductCount(id) > 0)
                throw new InvalidOperationException("Không thể xóa chất liệu đang có sản phẩm.");

            existing.IsActive = false;
            _unitOfWork.Materials.Update(existing);
            _unitOfWork.Complete();
        }

        public int GetProductCount(int materialId)
        {
            return _unitOfWork.Products.Count(p => p.MaterialId == materialId && p.IsActive);
        }
    }
}
