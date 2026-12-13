using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace FashionStore.Services.Implementations
{
    public class BrandService : IBrandService
    {
        private readonly IUnitOfWork _unitOfWork;

        public BrandService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Brand GetById(int id)
        {
            return _unitOfWork.Brands.GetById(id);
        }

        public Brand GetBySlug(string slug)
        {
            return _unitOfWork.Brands.GetBySlug(slug);
        }

        public IEnumerable<Brand> GetAll()
        {
            return _unitOfWork.Brands.Query(asNoTracking: true)
                .OrderBy(b => b.DisplayOrder)
                .ThenBy(b => b.BrandName)
                .ToList();
        }

        public IEnumerable<Brand> GetActiveBrands()
        {
            return _unitOfWork.Brands.GetActiveBrands();
        }

        public void Add(Brand brand)
        {
            if (brand == null)
                throw new ArgumentNullException(nameof(brand));

            if (string.IsNullOrWhiteSpace(brand.BrandName))
                throw new ArgumentException("Tên thương hiệu không được để trống.");

            brand.BrandName = brand.BrandName.Trim();
            if (_unitOfWork.Brands.NameExists(brand.BrandName))
                throw new InvalidOperationException("Thương hiệu này đã tồn tại.");

            if (string.IsNullOrWhiteSpace(brand.Slug))
                brand.Slug = GenerateSlug(brand.BrandName);

            brand.CreatedDate = DateTime.Now;
            _unitOfWork.Brands.Add(brand);
            _unitOfWork.Complete();
        }

        public void Update(Brand brand)
        {
            if (brand == null)
                throw new ArgumentNullException(nameof(brand));

            var existing = _unitOfWork.Brands.GetById(brand.Id);
            if (existing == null)
                throw new InvalidOperationException("Thương hiệu không tồn tại.");

            if (string.IsNullOrWhiteSpace(brand.BrandName))
                throw new ArgumentException("Tên thương hiệu không được để trống.");

            var trimmedName = brand.BrandName.Trim();
            if (_unitOfWork.Brands.NameExists(trimmedName, brand.Id))
                throw new InvalidOperationException("Tên thương hiệu đã được sử dụng.");

            if (existing.IsActive && !brand.IsActive && GetProductCount(brand.Id) > 0)
                throw new InvalidOperationException("Không thể tạm ngưng thương hiệu đang có sản phẩm hoạt động.");

            existing.BrandName = trimmedName;
            existing.Slug = string.IsNullOrWhiteSpace(brand.Slug) ? GenerateSlug(trimmedName) : brand.Slug.Trim();
            existing.LogoUrl = brand.LogoUrl;
            existing.OriginCountry = brand.OriginCountry;
            existing.Description = brand.Description;
            existing.DisplayOrder = brand.DisplayOrder;
            existing.IsActive = brand.IsActive;
            existing.UpdatedDate = DateTime.Now;

            _unitOfWork.Brands.Update(existing);
            _unitOfWork.Complete();
        }

        public void Delete(int id)
        {
            var existing = _unitOfWork.Brands.GetById(id);
            if (existing == null)
                throw new InvalidOperationException("Thương hiệu không tồn tại.");

            if (GetProductCount(id) > 0)
                throw new InvalidOperationException("Không thể xóa thương hiệu đang có sản phẩm.");

            existing.IsActive = false;
            existing.UpdatedDate = DateTime.Now;
            _unitOfWork.Brands.Update(existing);
            _unitOfWork.Complete();
        }

        public int GetProductCount(int brandId)
        {
            return _unitOfWork.Products.Count(p => p.BrandId == brandId && p.IsActive);
        }

        private static string GenerateSlug(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var normalized = text.Trim().Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            var slug = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
            slug = Regex.Replace(slug, @"[^a-z0-9\s-]", string.Empty);
            slug = Regex.Replace(slug, @"\s+", "-").Trim('-');
            return slug;
        }
    }
}
