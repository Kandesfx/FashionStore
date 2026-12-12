using System.Collections.Generic;
using FashionStore.Models.Shipping;

namespace FashionStore.Services.Interfaces
{
    public interface IShippingService
    {
        ShippingProviderStatus GetProviderStatus();
        List<LocationOption> GetProvinces();
        List<LocationOption> GetDistricts(int provinceId);
        List<LocationOption> GetWards(int districtId);
        ShippingFeeResult CalculateShippingFee(ShippingFeeRequest request);
        int EstimateWeightGrams(int totalQuantity);
    }
}
