using FashionStore.Models.Entities;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class ProductVariantService : IProductVariantService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductVariantService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public IEnumerable<ProductVariant> GetByProductId(int productId)
        {
            return _unitOfWork.ProductVariants.GetByProductId(productId);
        }

        public void ReplaceVariants(int productId, IEnumerable<ProductVariant> variants)
        {
            var incoming = (variants ?? Enumerable.Empty<ProductVariant>()).ToList();

            // Kiểm tra trùng lặp Size + Color trong cùng sản phẩm
            var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var v in incoming)
            {
                if (v.Stock < 0)
                    throw new ArgumentException("Tồn kho biến thể không được âm.");
                if (v.Price.HasValue && v.Price.Value < 0)
                    throw new ArgumentException("Giá biến thể không được âm.");

                var key = $"{v.SizeId?.ToString() ?? v.Size?.Trim() ?? ""}|{v.ColorId?.ToString() ?? v.Color?.Trim() ?? ""}";
                if (key != "|" && !seenKeys.Add(key))
                {
                    throw new ArgumentException($"Bị trùng tổ hợp Size / Màu ({v.Size ?? ""} - {v.Color ?? ""}) trong danh sách biến thể.");
                }
            }

            var existingList = _unitOfWork.ProductVariants.Find(pv => pv.ProductId == productId).ToList();
            var matchedExistingIds = new HashSet<int>();

            foreach (var v in incoming)
            {
                ProductVariant match = null;
                if (v.Id > 0)
                {
                    match = existingList.FirstOrDefault(e => e.Id == v.Id && !matchedExistingIds.Contains(e.Id));
                }
                if (match == null)
                {
                    match = existingList.FirstOrDefault(e =>
                        !matchedExistingIds.Contains(e.Id) &&
                        ((e.SizeId == v.SizeId && e.ColorId == v.ColorId && (v.SizeId.HasValue || v.ColorId.HasValue)) ||
                         (!v.SizeId.HasValue && !v.ColorId.HasValue &&
                          string.Equals(e.Size ?? "", v.Size ?? "", StringComparison.OrdinalIgnoreCase) &&
                          string.Equals(e.Color ?? "", v.Color ?? "", StringComparison.OrdinalIgnoreCase))));
                }
                if (match == null && !string.IsNullOrWhiteSpace(v.SKU))
                {
                    match = existingList.FirstOrDefault(e =>
                        !matchedExistingIds.Contains(e.Id) &&
                        string.Equals(e.SKU, v.SKU, StringComparison.OrdinalIgnoreCase));
                }

                if (match != null)
                {
                    matchedExistingIds.Add(match.Id);
                    match.SKU = v.SKU;
                    match.SizeId = v.SizeId;
                    match.ColorId = v.ColorId;
                    match.Size = v.Size;
                    match.Color = v.Color;
                    match.Price = v.Price;
                    match.Stock = v.Stock;
                    match.ImageUrl = v.ImageUrl ?? match.ImageUrl;
                    match.IsActive = true;
                    _unitOfWork.ProductVariants.Update(match);
                }
                else
                {
                    v.ProductId = productId;
                    v.IsActive = true;
                    v.CreatedDate = DateTime.Now;
                    _unitOfWork.ProductVariants.Add(v);
                }
            }

            // Các biến thể cũ không còn trong danh sách mới: xóa mềm nếu đã có phát sinh đơn/kho, xóa cứng nếu chưa
            foreach (var oldVariant in existingList.Where(e => !matchedExistingIds.Contains(e.Id)))
            {
                bool isReferenced =
                    _unitOfWork.OrderDetails.Exists(od => od.ProductVariantId == oldVariant.Id) ||
                    _unitOfWork.InventoryTransactions.Exists(it => it.ProductVariantId == oldVariant.Id) ||
                    _unitOfWork.StockReceipts.Query(true).Any(sr => sr.Details.Any(srd => srd.ProductVariantId == oldVariant.Id));

                var staleCartItems = _unitOfWork.CartItems.Find(ci => ci.ProductVariantId == oldVariant.Id).ToList();
                if (staleCartItems.Any())
                {
                    _unitOfWork.CartItems.RemoveRange(staleCartItems);
                }

                if (isReferenced)
                {
                    oldVariant.IsActive = false;
                    oldVariant.Stock = 0;
                    _unitOfWork.ProductVariants.Update(oldVariant);
                }
                else
                {
                    _unitOfWork.ProductVariants.Remove(oldVariant);
                }
            }

            _unitOfWork.Complete();
        }
    }
}

