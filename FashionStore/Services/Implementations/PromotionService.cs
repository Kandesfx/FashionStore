using FashionStore.Models.Entities;
using FashionStore.Models.ViewModels;
using FashionStore.Repositories.Interfaces;
using FashionStore.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace FashionStore.Services.Implementations
{
    public class PromotionService : IPromotionService
    {
        private readonly IUnitOfWork _unitOfWork;
        private static readonly string[] AllowedPromotionTypes = { "Percentage", "FixedAmount", "BuyXGetY", "FreeShipping" };

        public PromotionService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public Promotion GetById(int id)
        {
            return _unitOfWork.Promotions.GetById(id);
        }

        public IEnumerable<Promotion> GetAll()
        {
            return _unitOfWork.Promotions.GetAll();
        }

        public IEnumerable<Promotion> GetActivePromotions()
        {
            return _unitOfWork.Promotions.GetActivePromotions();
        }

        private static void ValidateAndNormalizePromotion(Promotion promotion)
        {
            if (promotion == null)
                throw new ArgumentNullException(nameof(promotion));

            if (string.IsNullOrWhiteSpace(promotion.Name))
                throw new ArgumentException("Tên khuyến mãi không được để trống.");

            if (promotion.StartDate >= promotion.EndDate)
                throw new ArgumentException("Ngày kết thúc phải sau ngày bắt đầu.");

            if (string.IsNullOrWhiteSpace(promotion.PromotionType) || !AllowedPromotionTypes.Contains(promotion.PromotionType))
                throw new ArgumentException("Loại khuyến mãi không hợp lệ.");

            if (promotion.MinimumOrderAmount.HasValue && promotion.MinimumOrderAmount < 0)
                throw new ArgumentException("Giá trị đơn tối thiểu không được âm.");

            if (promotion.MaximumDiscountAmount.HasValue && promotion.MaximumDiscountAmount < 0)
                throw new ArgumentException("Giá trị giảm tối đa không được âm.");

            if (promotion.UsageLimit.HasValue && promotion.UsageLimit <= 0)
                throw new ArgumentException("Giới hạn số lượt sử dụng phải lớn hơn 0.");

            switch (promotion.PromotionType)
            {
                case "Percentage":
                    if (!promotion.DiscountPercentage.HasValue || promotion.DiscountPercentage <= 0 || promotion.DiscountPercentage > 100)
                        throw new ArgumentException("Phần trăm giảm giá phải lớn hơn 0 và tối đa 100.");
                    promotion.DiscountAmount = null;
                    break;

                case "FixedAmount":
                    if (!promotion.DiscountAmount.HasValue || promotion.DiscountAmount <= 0)
                        throw new ArgumentException("Số tiền giảm giá phải lớn hơn 0.");
                    promotion.DiscountPercentage = null;
                    break;

                case "BuyXGetY":
                    if (!promotion.DiscountPercentage.HasValue || promotion.DiscountPercentage < 1 || promotion.DiscountPercentage > 100)
                        throw new ArgumentException("Số lượng mua (X) phải là số nguyên từ 1 đến 100.");
                    if (!promotion.DiscountAmount.HasValue || promotion.DiscountAmount < 1)
                        throw new ArgumentException("Số lượng tặng (Y) phải là số nguyên lớn hơn hoặc bằng 1.");
                    promotion.DiscountPercentage = Math.Round(promotion.DiscountPercentage.Value, 0);
                    promotion.DiscountAmount = Math.Round(promotion.DiscountAmount.Value, 0);
                    break;

                case "FreeShipping":
                    promotion.DiscountPercentage = null;
                    promotion.DiscountAmount = null;
                    break;
            }
        }

        public void Create(Promotion promotion)
        {
            ValidateAndNormalizePromotion(promotion);

            promotion.UsedCount = 0;
            promotion.CreatedDate = DateTime.Now;
            _unitOfWork.Promotions.Add(promotion);
            _unitOfWork.Complete();
        }

        public void Update(Promotion promotion)
        {
            if (promotion == null)
                throw new ArgumentNullException(nameof(promotion));

            var existingPromotion = _unitOfWork.Promotions.GetById(promotion.Id);
            if (existingPromotion == null)
                throw new ArgumentException("Khuyến mãi không tồn tại.");

            ValidateAndNormalizePromotion(promotion);

            existingPromotion.Name = promotion.Name;
            existingPromotion.Description = promotion.Description;
            existingPromotion.PromotionType = promotion.PromotionType;
            existingPromotion.DiscountPercentage = promotion.DiscountPercentage;
            existingPromotion.DiscountAmount = promotion.DiscountAmount;
            existingPromotion.MinimumOrderAmount = promotion.MinimumOrderAmount;
            existingPromotion.MaximumDiscountAmount = promotion.MaximumDiscountAmount;
            existingPromotion.StartDate = promotion.StartDate;
            existingPromotion.EndDate = promotion.EndDate;
            existingPromotion.UsageLimit = promotion.UsageLimit;
            existingPromotion.IsActive = promotion.IsActive;
            existingPromotion.UpdatedDate = DateTime.Now;

            _unitOfWork.Promotions.Update(existingPromotion);
            _unitOfWork.Complete();
        }

        public void Delete(int id)
        {
            var promotion = _unitOfWork.Promotions.GetById(id);
            if (promotion == null)
                throw new ArgumentException("Khuyến mãi không tồn tại.");

            var targets = _unitOfWork.PromotionTargets.Find(pt => pt.PromotionId == id).ToList();
            if (targets.Any())
            {
                _unitOfWork.PromotionTargets.RemoveRange(targets);
            }

            _unitOfWork.Promotions.Remove(promotion);
            _unitOfWork.Complete();
        }

        public IEnumerable<Promotion> GetApplicablePromotions(int? productId = null, int? categoryId = null, decimal? orderAmount = null)
        {
            IEnumerable<Promotion> promotions;

            if (productId.HasValue)
            {
                promotions = _unitOfWork.Promotions.GetPromotionsForProduct(productId.Value);
            }
            else if (categoryId.HasValue)
            {
                promotions = _unitOfWork.Promotions.GetPromotionsForCategory(categoryId.Value);
            }
            else
            {
                promotions = GetActivePromotions();
            }

            if (orderAmount.HasValue)
            {
                promotions = promotions.Where(p => !p.MinimumOrderAmount.HasValue || p.MinimumOrderAmount <= orderAmount.Value);
            }

            return promotions
                .Where(p => !p.UsageLimit.HasValue || p.UsedCount < p.UsageLimit.Value)
                .ToList();
        }

        public decimal CalculateDiscount(int promotionId, decimal orderAmount)
        {
            var promotion = _unitOfWork.Promotions.GetById(promotionId);
            if (promotion == null || orderAmount <= 0)
                return 0;

            if (!IsPromotionApplicable(promotionId, orderAmount))
                return 0;

            decimal discount = 0;

            switch (promotion.PromotionType)
            {
                case "Percentage":
                    if (promotion.DiscountPercentage.HasValue)
                    {
                        discount = Math.Round(orderAmount * promotion.DiscountPercentage.Value / 100m, 0);
                    }
                    break;
                case "FixedAmount":
                    if (promotion.DiscountAmount.HasValue)
                    {
                        discount = promotion.DiscountAmount.Value;
                    }
                    break;
                default:
                    return 0;
            }

            if (promotion.MaximumDiscountAmount.HasValue && promotion.MaximumDiscountAmount.Value > 0 && discount > promotion.MaximumDiscountAmount.Value)
            {
                discount = promotion.MaximumDiscountAmount.Value;
            }

            if (discount > orderAmount)
            {
                discount = orderAmount;
            }

            return Math.Max(0m, discount);
        }

        public Promotion GetBestPromotion(decimal orderAmount, int? productId = null, int? categoryId = null)
        {
            var applicablePromotions = GetApplicablePromotions(productId, categoryId, orderAmount).ToList();
            if (!applicablePromotions.Any())
                return null;

            Promotion bestPromotion = null;
            decimal maxDiscount = 0;

            foreach (var promotion in applicablePromotions)
            {
                decimal discount = CalculateDiscount(promotion.Id, orderAmount);
                if (discount > maxDiscount)
                {
                    maxDiscount = discount;
                    bestPromotion = promotion;
                }
            }

            return bestPromotion;
        }

        public bool IsPromotionValid(int promotionId)
        {
            var promotion = _unitOfWork.Promotions.GetById(promotionId);
            if (promotion == null)
                return false;

            var now = DateTime.Now;
            if (!promotion.IsActive || promotion.StartDate > now || promotion.EndDate < now)
                return false;

            if (promotion.UsageLimit.HasValue && promotion.UsedCount >= promotion.UsageLimit.Value)
                return false;

            return true;
        }

        public bool IsPromotionApplicable(int promotionId, decimal orderAmount, int? productId = null, int? categoryId = null)
        {
            if (!IsPromotionValid(promotionId))
                return false;

            var promotion = _unitOfWork.Promotions.GetById(promotionId);
            if (promotion == null)
                return false;

            if (promotion.MinimumOrderAmount.HasValue && orderAmount < promotion.MinimumOrderAmount.Value)
                return false;

            if (productId.HasValue || categoryId.HasValue)
            {
                var targets = _unitOfWork.PromotionTargets.GetByPromotionId(promotionId).ToList();
                if (targets.Any() && !targets.Any(t => t.TargetType == "All"))
                {
                    bool matched = false;
                    if (productId.HasValue)
                    {
                        var prod = _unitOfWork.Products.GetById(productId.Value);
                        if (prod != null)
                        {
                            var cat = _unitOfWork.Categories.GetById(prod.CategoryId);
                            int? parentCatId = cat?.ParentCategoryId;
                            matched = targets.Any(t =>
                                (t.TargetType == "Product" && t.TargetId == prod.Id) ||
                                (t.TargetType == "Category" && (t.TargetId == prod.CategoryId || (parentCatId.HasValue && t.TargetId == parentCatId.Value))) ||
                                (prod.BrandId.HasValue && t.TargetType == "Brand" && t.TargetId == prod.BrandId.Value));
                        }
                    }
                    else if (categoryId.HasValue)
                    {
                        var cat = _unitOfWork.Categories.GetById(categoryId.Value);
                        int? parentCatId = cat?.ParentCategoryId;
                        matched = targets.Any(t =>
                            t.TargetType == "Category" &&
                            (t.TargetId == categoryId.Value || (parentCatId.HasValue && t.TargetId == parentCatId.Value)));
                    }

                    if (!matched) return false;
                }
            }

            return true;
        }

        public PromotionEvaluationResult EvaluateCartPromotions(IEnumerable<CartItemViewModel> cartItems, decimal shippingFee)
        {
            var result = new PromotionEvaluationResult();
            var items = (cartItems ?? Enumerable.Empty<CartItemViewModel>()).Where(i => i != null && i.Quantity > 0).ToList();
            if (!items.Any())
            {
                return result;
            }

            var activePromotions = GetActivePromotions()
                .Where(p => !p.UsageLimit.HasValue || p.UsedCount < p.UsageLimit.Value)
                .ToList();

            if (!activePromotions.Any())
            {
                return result;
            }

            var cartSubtotal = items.Sum(i => i.SubTotal);
            var productIds = items.Select(i => i.ProductId).Distinct().ToList();
            var productsMap = _unitOfWork.Products.Find(p => productIds.Contains(p.Id)).ToDictionary(p => p.Id);
            var categoryIds = productsMap.Values.Select(p => p.CategoryId).Distinct().ToList();
            var categoriesMap = _unitOfWork.Categories.Find(c => categoryIds.Contains(c.Id)).ToDictionary(c => c.Id);

            var allTargets = _unitOfWork.PromotionTargets.GetAll().GroupBy(t => t.PromotionId).ToDictionary(g => g.Key, g => g.ToList());
            var hintMessages = new List<string>();

            Promotion bestProductPromo = null;
            decimal bestProductDiscount = 0m;
            int bestFreeUnits = 0;
            string bestFreeDescription = null;

            Promotion bestShipPromo = null;
            decimal bestShipDiscount = 0m;

            foreach (var promo in activePromotions)
            {
                if (promo.MinimumOrderAmount.HasValue && cartSubtotal < promo.MinimumOrderAmount.Value)
                {
                    continue;
                }

                List<PromotionTarget> promoTargets;
                allTargets.TryGetValue(promo.Id, out promoTargets);

                List<CartItemViewModel> matchingItems;
                if (promoTargets == null || !promoTargets.Any() || promoTargets.Any(t => t.TargetType == "All"))
                {
                    matchingItems = items;
                }
                else
                {
                    matchingItems = items.Where(item =>
                    {
                        if (!productsMap.TryGetValue(item.ProductId, out var prod))
                            return false;

                        categoriesMap.TryGetValue(prod.CategoryId, out var cat);
                        int? parentCatId = cat?.ParentCategoryId;

                        return promoTargets.Any(t =>
                            (t.TargetType == "Product" && t.TargetId == prod.Id) ||
                            (t.TargetType == "Category" && (t.TargetId == prod.CategoryId || (parentCatId.HasValue && t.TargetId == parentCatId.Value))) ||
                            (prod.BrandId.HasValue && t.TargetType == "Brand" && t.TargetId == prod.BrandId.Value));
                    }).ToList();
                }

                if (!matchingItems.Any())
                {
                    continue;
                }

                var eligibleSubtotal = matchingItems.Sum(i => i.SubTotal);

                if (promo.PromotionType == "FreeShipping")
                {
                    var shipDisc = shippingFee > 0
                        ? (promo.MaximumDiscountAmount.HasValue && promo.MaximumDiscountAmount.Value > 0
                            ? Math.Min(shippingFee, promo.MaximumDiscountAmount.Value)
                            : shippingFee)
                        : 0m;

                    if (shipDisc > bestShipDiscount || (shipDisc == 0m && bestShipPromo == null))
                    {
                        bestShipDiscount = shipDisc;
                        bestShipPromo = promo;
                    }
                    continue;
                }

                decimal discount = 0m;
                int freeUnits = 0;
                string freeDesc = null;

                switch (promo.PromotionType)
                {
                    case "Percentage":
                        if (promo.DiscountPercentage.HasValue && promo.DiscountPercentage.Value > 0)
                        {
                            discount = Math.Round(eligibleSubtotal * promo.DiscountPercentage.Value / 100m, 0);
                        }
                        break;

                    case "FixedAmount":
                        if (promo.DiscountAmount.HasValue && promo.DiscountAmount.Value > 0)
                        {
                            discount = Math.Min(eligibleSubtotal, promo.DiscountAmount.Value);
                        }
                        break;

                    case "BuyXGetY":
                        int x = promo.BuyQuantity;
                        int y = promo.GetQuantity;
                        if (x >= 1 && y >= 1)
                        {
                            int totalQty = matchingItems.Sum(i => i.Quantity);
                            int cycleSize = x + y;
                            int completedSets = totalQty / cycleSize;
                            freeUnits = completedSets * y;

                            if (freeUnits > 0)
                            {
                                var expandedUnitPrices = new List<decimal>();
                                foreach (var mi in matchingItems)
                                {
                                    var unitPrice = mi.Quantity > 0 ? (mi.SubTotal / mi.Quantity) : mi.FinalPrice;
                                    for (int q = 0; q < mi.Quantity; q++)
                                    {
                                        expandedUnitPrices.Add(unitPrice);
                                    }
                                }
                                expandedUnitPrices.Sort();
                                discount = expandedUnitPrices.Take(freeUnits).Sum();
                                freeDesc = $"Tặng miễn phí {freeUnits} sản phẩm ({promo.PromotionSummary})";
                            }
                            else
                            {
                                int remainder = totalQty % cycleSize;
                                if (remainder >= x)
                                {
                                    int needMore = cycleSize - remainder;
                                    hintMessages.Add($"{promo.Name} ({promo.PromotionSummary}): Thêm {needMore} sản phẩm nữa để được tặng {y} sản phẩm miễn phí!");
                                }
                                else if (totalQty > 0)
                                {
                                    int needToQualify = cycleSize - totalQty;
                                    hintMessages.Add($"{promo.Name} ({promo.PromotionSummary}): Chọn thêm {needToQualify} sản phẩm hợp lệ để được tặng {y} sản phẩm!");
                                }
                            }
                        }
                        break;
                }

                if (promo.MaximumDiscountAmount.HasValue && promo.MaximumDiscountAmount.Value > 0 && discount > promo.MaximumDiscountAmount.Value)
                {
                    discount = promo.MaximumDiscountAmount.Value;
                }

                discount = Math.Min(eligibleSubtotal, Math.Max(0m, discount));

                if (discount > bestProductDiscount)
                {
                    bestProductDiscount = discount;
                    bestProductPromo = promo;
                    bestFreeUnits = freeUnits;
                    bestFreeDescription = freeDesc;
                }
            }

            if (bestProductPromo != null && bestProductDiscount > 0)
            {
                result.BestProductPromotionId = bestProductPromo.Id;
                result.BestProductPromotionName = bestProductPromo.Name;
                result.BestProductPromotionType = bestProductPromo.PromotionType;
                result.BestProductPromotionSummary = bestProductPromo.PromotionSummary;
                result.ProductDiscountAmount = bestProductDiscount;
                result.FreeUnits = bestFreeUnits;
                result.Details.Add(new PromotionAppliedDetail
                {
                    PromotionId = bestProductPromo.Id,
                    Name = bestProductPromo.Name,
                    PromotionType = bestProductPromo.PromotionType,
                    Summary = bestProductPromo.PromotionSummary,
                    ProductDiscountAmount = bestProductDiscount,
                    FreeUnits = bestFreeUnits,
                    FreeItemDescription = bestFreeDescription
                });
            }

            if (bestShipPromo != null)
            {
                result.BestShippingPromotionId = bestShipPromo.Id;
                result.BestShippingPromotionName = bestShipPromo.Name;
                result.ShippingDiscountAmount = bestShipDiscount;
                result.Details.Add(new PromotionAppliedDetail
                {
                    PromotionId = bestShipPromo.Id,
                    Name = bestShipPromo.Name,
                    PromotionType = bestShipPromo.PromotionType,
                    Summary = bestShipPromo.PromotionSummary,
                    ShippingDiscountAmount = bestShipDiscount
                });
                if (shippingFee <= 0)
                {
                    hintMessages.Add($"{bestShipPromo.Name}: {bestShipPromo.PromotionSummary} sẽ được áp dụng ở bước thanh toán.");
                }
            }

            if (hintMessages.Any())
            {
                result.HintMessage = string.Join(" | ", hintMessages.Distinct());
            }

            return result;
        }

        public void RecordUsage(int promotionId)
        {
            var promotion = _unitOfWork.Promotions.GetById(promotionId);
            if (promotion == null) return;

            if (!promotion.UsageLimit.HasValue || promotion.UsedCount < promotion.UsageLimit.Value)
            {
                promotion.UsedCount++;
                promotion.UpdatedDate = DateTime.Now;
                _unitOfWork.Promotions.Update(promotion);
                _unitOfWork.Complete();
            }
        }

        public IEnumerable<PromotionTarget> GetTargets(int promotionId)
        {
            return _unitOfWork.PromotionTargets.GetByPromotionId(promotionId);
        }

        public void ReplaceTargets(int promotionId, string targetType, IEnumerable<int> targetIds)
        {
            var normalizedType = string.IsNullOrWhiteSpace(targetType) ? "All" : targetType.Trim();
            var validTypes = new[] { "All", "Category", "Brand", "Product" };
            if (!validTypes.Contains(normalizedType))
                normalizedType = "All";

            var ids = (targetIds ?? Enumerable.Empty<int>()).Where(id => id > 0).Distinct().ToList();
            if (normalizedType != "All" && !ids.Any())
            {
                throw new ArgumentException("Vui lòng chọn ít nhất một danh mục, thương hiệu hoặc sản phẩm áp dụng.");
            }

            var existing = _unitOfWork.PromotionTargets.Find(pt => pt.PromotionId == promotionId).ToList();
            if (existing.Any())
            {
                _unitOfWork.PromotionTargets.RemoveRange(existing);
            }

            if (normalizedType == "All")
            {
                _unitOfWork.PromotionTargets.Add(new PromotionTarget
                {
                    PromotionId = promotionId,
                    TargetType = "All",
                    TargetId = null
                });
            }
            else
            {
                foreach (var targetId in ids)
                {
                    _unitOfWork.PromotionTargets.Add(new PromotionTarget
                    {
                        PromotionId = promotionId,
                        TargetType = normalizedType,
                        TargetId = targetId
                    });
                }
            }

            _unitOfWork.Complete();
        }
    }
}

