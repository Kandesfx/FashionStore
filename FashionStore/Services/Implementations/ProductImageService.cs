using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class ProductImageService : IProductImageService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductImageService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<ProductImage> GetByProductId(int productId)
        {
            return _unitOfWork.ProductImages.Query(asNoTracking: true)
                .Include(pi => pi.Color)
                .Where(pi => pi.ProductId == productId)
                .OrderByDescending(pi => pi.IsPrimary)
                .ThenBy(pi => pi.DisplayOrder)
                .ThenBy(pi => pi.Id)
                .ToList();
        }

        public void ReplaceImages(int productId, IEnumerable<ProductImage> images)
        {
            var existing = _unitOfWork.ProductImages.Find(pi => pi.ProductId == productId).ToList();
            if (existing.Any())
            {
                _unitOfWork.ProductImages.RemoveRange(existing);
            }

            var cleanImages = (images ?? Enumerable.Empty<ProductImage>())
                .Where(img => img != null && !string.IsNullOrWhiteSpace(img.ImageUrl))
                .Select((img, idx) => new ProductImage
                {
                    ProductId = productId,
                    ColorId = img.ColorId,
                    ProductVariantId = img.ProductVariantId,
                    ImageUrl = img.ImageUrl.Trim(),
                    AltText = string.IsNullOrWhiteSpace(img.AltText) ? null : img.AltText.Trim(),
                    IsPrimary = img.IsPrimary,
                    DisplayOrder = img.DisplayOrder > 0 ? img.DisplayOrder : idx + 1,
                    CreatedDate = DateTime.Now
                })
                .ToList();

            if (cleanImages.Any() && !cleanImages.Any(i => i.IsPrimary))
            {
                cleanImages[0].IsPrimary = true;
            }
            else if (cleanImages.Count(i => i.IsPrimary) > 1)
            {
                bool foundFirst = false;
                foreach (var img in cleanImages)
                {
                    if (img.IsPrimary)
                    {
                        if (!foundFirst) foundFirst = true;
                        else img.IsPrimary = false;
                    }
                }
            }

            if (cleanImages.Any())
            {
                _unitOfWork.ProductImages.AddRange(cleanImages);
            }

            _unitOfWork.Complete();
        }
    }
}
