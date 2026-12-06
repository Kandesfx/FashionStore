using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class AttributeService : IAttributeService
    {
        private readonly IUnitOfWork _unitOfWork;

        public AttributeService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<Size> GetAllSizes()
        {
            return _unitOfWork.Sizes.Query(asNoTracking: true)
                .OrderBy(s => s.DisplayOrder)
                .ThenBy(s => s.SizeCode)
                .ToList();
        }

        public IEnumerable<Size> GetActiveSizes(string sizeGroup = null)
        {
            return _unitOfWork.Sizes.GetActiveSizes(sizeGroup);
        }

        public Size GetSizeById(int id)
        {
            return _unitOfWork.Sizes.GetById(id);
        }

        public void AddSize(Size size)
        {
            if (size == null)
                throw new ArgumentNullException(nameof(size));

            if (string.IsNullOrWhiteSpace(size.SizeCode))
                throw new ArgumentException("Mã size không được để trống.");

            size.SizeCode = size.SizeCode.Trim();
            size.SizeGroup = string.IsNullOrWhiteSpace(size.SizeGroup) ? "Top" : size.SizeGroup.Trim();

            var duplicate = _unitOfWork.Sizes.GetByCodeAndGroup(size.SizeCode, size.SizeGroup);
            if (duplicate != null)
                throw new InvalidOperationException($"Size '{size.SizeCode}' đã tồn tại trong nhóm '{size.SizeGroup}'.");

            _unitOfWork.Sizes.Add(size);
            _unitOfWork.Complete();
        }

        public void UpdateSize(Size size)
        {
            if (size == null)
                throw new ArgumentNullException(nameof(size));

            var existing = _unitOfWork.Sizes.GetById(size.Id);
            if (existing == null)
                throw new InvalidOperationException("Size không tồn tại.");

            if (string.IsNullOrWhiteSpace(size.SizeCode))
                throw new ArgumentException("Mã size không được để trống.");

            var code = size.SizeCode.Trim();
            var group = string.IsNullOrWhiteSpace(size.SizeGroup) ? existing.SizeGroup : size.SizeGroup.Trim();
            var duplicate = _unitOfWork.Sizes.GetByCodeAndGroup(code, group);
            if (duplicate != null && duplicate.Id != existing.Id)
                throw new InvalidOperationException($"Size '{code}' đã tồn tại trong nhóm '{group}'.");

            existing.SizeCode = code;
            existing.SizeName = string.IsNullOrWhiteSpace(size.SizeName) ? $"Size {code}" : size.SizeName.Trim();
            existing.SizeGroup = group;
            existing.DisplayOrder = size.DisplayOrder;
            existing.IsActive = size.IsActive;

            _unitOfWork.Sizes.Update(existing);
            _unitOfWork.Complete();
        }

        public void ToggleSizeStatus(int id)
        {
            var existing = _unitOfWork.Sizes.GetById(id);
            if (existing == null)
                throw new InvalidOperationException("Size không tồn tại.");

            existing.IsActive = !existing.IsActive;
            _unitOfWork.Sizes.Update(existing);
            _unitOfWork.Complete();
        }

        public IEnumerable<Color> GetAllColors()
        {
            return _unitOfWork.Colors.Query(asNoTracking: true)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.ColorName)
                .ToList();
        }

        public IEnumerable<Color> GetActiveColors()
        {
            return _unitOfWork.Colors.GetActiveColors();
        }

        public Color GetColorById(int id)
        {
            return _unitOfWork.Colors.GetById(id);
        }

        public void AddColor(Color color)
        {
            if (color == null)
                throw new ArgumentNullException(nameof(color));

            if (string.IsNullOrWhiteSpace(color.ColorName))
                throw new ArgumentException("Tên màu không được để trống.");

            color.ColorName = color.ColorName.Trim();
            if (_unitOfWork.Colors.GetByName(color.ColorName) != null)
                throw new InvalidOperationException($"Màu '{color.ColorName}' đã tồn tại.");

            _unitOfWork.Colors.Add(color);
            _unitOfWork.Complete();
        }

        public void UpdateColor(Color color)
        {
            if (color == null)
                throw new ArgumentNullException(nameof(color));

            var existing = _unitOfWork.Colors.GetById(color.Id);
            if (existing == null)
                throw new InvalidOperationException("Màu sắc không tồn tại.");

            if (string.IsNullOrWhiteSpace(color.ColorName))
                throw new ArgumentException("Tên màu không được để trống.");

            var name = color.ColorName.Trim();
            var duplicate = _unitOfWork.Colors.GetByName(name);
            if (duplicate != null && duplicate.Id != existing.Id)
                throw new InvalidOperationException($"Màu '{name}' đã tồn tại.");

            existing.ColorName = name;
            existing.HexCode = color.HexCode?.Trim();
            existing.DisplayOrder = color.DisplayOrder;
            existing.IsActive = color.IsActive;

            _unitOfWork.Colors.Update(existing);
            _unitOfWork.Complete();
        }

        public void ToggleColorStatus(int id)
        {
            var existing = _unitOfWork.Colors.GetById(id);
            if (existing == null)
                throw new InvalidOperationException("Màu sắc không tồn tại.");

            existing.IsActive = !existing.IsActive;
            _unitOfWork.Colors.Update(existing);
            _unitOfWork.Complete();
        }
    }
}
