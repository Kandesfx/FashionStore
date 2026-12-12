using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Caching;
using FashionStore.Models.Shipping;
using FashionStore.Services.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FashionStore.Services.Implementations
{
    public class ShippingService : IShippingService
    {
        private static readonly HttpClient _httpClient;
        private const string DefaultGhnBaseUrl = "https://online-gateway.ghn.vn/shiip/public-api";
        private const string VietnamOpenApiBaseUrl = "https://provinces.open-api.vn/api/v1";
        private const int MinWeightGrams = 200;
        private const int MaxWeightGrams = 30000;

        static ShippingService()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(5)
            };
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json");
        }

        private class GhnConfig
        {
            public string BaseUrl { get; set; }
            public string Token { get; set; }
            public int ShopId { get; set; }
            public int? FromDistrictId { get; set; }
            public string FromWardCode { get; set; }
            public int DefaultItemWeightGrams { get; set; }
            public string OriginProvince { get; set; }
            public string OriginDistrict { get; set; }
            public bool IsConfigured => !string.IsNullOrWhiteSpace(Token) && ShopId > 0;
            public string CachePrefix => IsConfigured
                ? $"ghn:{BaseUrl}:{ShopId}"
                : "vnapi:default";
        }

        private class GhnOriginInfo
        {
            public int DistrictId { get; set; }
            public string WardCode { get; set; }
        }

        private static GhnConfig LoadConfig()
        {
            var settings = ConfigurationManager.AppSettings;
            var baseUrl = (settings["GHN:BaseUrl"] ?? DefaultGhnBaseUrl).Trim().TrimEnd('/');
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl = DefaultGhnBaseUrl;
            }

            var token = (settings["GHN:Token"] ?? string.Empty).Trim();
            int.TryParse((settings["GHN:ShopId"] ?? string.Empty).Trim(), out int shopId);

            int? fromDistrictId = null;
            if (int.TryParse((settings["GHN:FromDistrictId"] ?? string.Empty).Trim(), out int parsedDistrict) && parsedDistrict > 0)
            {
                fromDistrictId = parsedDistrict;
            }

            var fromWardCode = (settings["GHN:FromWardCode"] ?? string.Empty).Trim();

            int itemWeight = 300;
            if (int.TryParse((settings["Shipping:DefaultItemWeightGrams"] ?? string.Empty).Trim(), out int parsedWeight) && parsedWeight > 0)
            {
                itemWeight = parsedWeight;
            }

            var originProvince = (settings["Shipping:OriginProvince"] ?? "Thành phố Hồ Chí Minh").Trim();
            if (string.IsNullOrWhiteSpace(originProvince)) originProvince = "Thành phố Hồ Chí Minh";

            var originDistrict = (settings["Shipping:OriginDistrict"] ?? "Quận Tân Phú").Trim();
            if (string.IsNullOrWhiteSpace(originDistrict)) originDistrict = "Quận Tân Phú";

            return new GhnConfig
            {
                BaseUrl = baseUrl,
                Token = token,
                ShopId = shopId,
                FromDistrictId = fromDistrictId,
                FromWardCode = fromWardCode,
                DefaultItemWeightGrams = itemWeight,
                OriginProvince = originProvince,
                OriginDistrict = originDistrict
            };
        }

        public ShippingProviderStatus GetProviderStatus()
        {
            var cfg = LoadConfig();
            return new ShippingProviderStatus
            {
                IsGhnConfigured = cfg.IsConfigured,
                DataSource = cfg.IsConfigured ? "GHN" : "VietnamOpenApi",
                OriginLabel = $"{cfg.OriginDistrict}, {cfg.OriginProvince}"
            };
        }

        public int EstimateWeightGrams(int totalQuantity)
        {
            var cfg = LoadConfig();
            var qty = Math.Max(1, totalQuantity);
            var weight = qty * cfg.DefaultItemWeightGrams;
            return Math.Max(MinWeightGrams, Math.Min(MaxWeightGrams, weight));
        }

        public List<LocationOption> GetProvinces()
        {
            var cfg = LoadConfig();
            var cacheKey = $"{cfg.CachePrefix}:provinces";
            var cached = GetFromCache<List<LocationOption>>(cacheKey);
            if (cached != null && cached.Count > 0)
            {
                return cached;
            }

            List<LocationOption> result = null;
            if (cfg.IsConfigured)
            {
                result = RunSync(() => FetchGhnProvincesAsync(cfg));
            }

            if (result == null || result.Count == 0)
            {
                result = RunSync(() => FetchOpenApiProvincesAsync());
            }

            if (result == null || result.Count == 0)
            {
                result = GetStaticProvinces();
            }

            result = SortProvinces(result);
            SetCache(cacheKey, result, TimeSpan.FromHours(24));
            return result;
        }

        public List<LocationOption> GetDistricts(int provinceId)
        {
            if (provinceId <= 0)
            {
                return new List<LocationOption>();
            }

            var cfg = LoadConfig();
            var cacheKey = $"{cfg.CachePrefix}:districts:{provinceId}";
            var cached = GetFromCache<List<LocationOption>>(cacheKey);
            if (cached != null && cached.Count > 0)
            {
                return cached;
            }

            List<LocationOption> result = null;
            if (cfg.IsConfigured)
            {
                result = RunSync(() => FetchGhnDistrictsAsync(cfg, provinceId));
            }

            if (result == null || result.Count == 0)
            {
                result = RunSync(() => FetchOpenApiDistrictsAsync(provinceId));
            }

            if (result == null || result.Count == 0)
            {
                result = GetStaticDistricts(provinceId);
            }

            result = result
                .Where(d => d != null && !string.IsNullOrWhiteSpace(d.Name))
                .OrderBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (result.Count > 0)
            {
                SetCache(cacheKey, result, TimeSpan.FromHours(24));
            }

            return result;
        }

        public List<LocationOption> GetWards(int districtId)
        {
            if (districtId <= 0)
            {
                return new List<LocationOption>();
            }

            var cfg = LoadConfig();
            var cacheKey = $"{cfg.CachePrefix}:wards:{districtId}";
            var cached = GetFromCache<List<LocationOption>>(cacheKey);
            if (cached != null && cached.Count > 0)
            {
                return cached;
            }

            List<LocationOption> result = null;
            if (cfg.IsConfigured)
            {
                result = RunSync(() => FetchGhnWardsAsync(cfg, districtId));
            }

            if (result == null || result.Count == 0)
            {
                result = RunSync(() => FetchOpenApiWardsAsync(districtId));
            }

            if (result == null || result.Count == 0)
            {
                result = GetStaticWards(districtId);
            }

            result = result
                .Where(w => w != null && !string.IsNullOrWhiteSpace(w.Name))
                .OrderBy(w => w.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            if (result.Count > 0)
            {
                SetCache(cacheKey, result, TimeSpan.FromHours(24));
            }

            return result;
        }

        public ShippingFeeResult CalculateShippingFee(ShippingFeeRequest request)
        {
            var cfg = LoadConfig();
            var req = request ?? new ShippingFeeRequest();
            var mode = NormalizeDeliveryMode(req.DeliveryMode);
            var weight = req.WeightGrams > 0
                ? Math.Max(MinWeightGrams, Math.Min(MaxWeightGrams, req.WeightGrams))
                : EstimateWeightGrams(req.TotalQuantity);

            if (cfg.IsConfigured && req.ToDistrictId.GetValueOrDefault() > 0 && !string.IsNullOrWhiteSpace(req.ToWardCode))
            {
                var ghnResult = RunSync(() => CalculateGhnFeeAsync(cfg, req, mode, weight));
                if (ghnResult != null)
                {
                    return ghnResult;
                }

                var fallbackFromError = CalculateFallbackFee(req, mode, weight, cfg, isGhnFallback: true);
                return fallbackFromError;
            }

            return CalculateFallbackFee(req, mode, weight, cfg, isGhnFallback: cfg.IsConfigured);
        }

        #region GHN HTTP Calls

        private async Task<List<LocationOption>> FetchGhnProvincesAsync(GhnConfig cfg)
        {
            try
            {
                var body = await SendGhnRequestAsync(cfg, HttpMethod.Get, "/master-data/province", null, includeShopId: false).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(body)) return null;

                var json = JObject.Parse(body);
                if (json["code"]?.Value<int>() != 200) return null;

                var list = new List<LocationOption>();
                var data = json["data"] as JArray;
                if (data == null) return null;

                foreach (var item in data)
                {
                    var id = item["ProvinceID"]?.Value<int>() ?? 0;
                    var name = item["ProvinceName"]?.Value<string>()?.Trim();
                    if (id <= 0 || string.IsNullOrWhiteSpace(name)) continue;
                    if (IsTestLocationName(name)) continue;

                    list.Add(new LocationOption
                    {
                        Id = id,
                        Code = id.ToString(CultureInfo.InvariantCulture),
                        Name = name
                    });
                }

                return list;
            }
            catch
            {
                return null;
            }
        }

        private async Task<List<LocationOption>> FetchGhnDistrictsAsync(GhnConfig cfg, int provinceId)
        {
            try
            {
                var payload = JsonConvert.SerializeObject(new { province_id = provinceId });
                var body = await SendGhnRequestAsync(cfg, HttpMethod.Post, "/master-data/district", payload, includeShopId: false).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(body)) return null;

                var json = JObject.Parse(body);
                if (json["code"]?.Value<int>() != 200) return null;

                var list = new List<LocationOption>();
                var data = json["data"] as JArray;
                if (data == null) return null;

                foreach (var item in data)
                {
                    var id = item["DistrictID"]?.Value<int>() ?? 0;
                    var name = item["DistrictName"]?.Value<string>()?.Trim();
                    if (id <= 0 || string.IsNullOrWhiteSpace(name)) continue;
                    if (IsTestLocationName(name)) continue;

                    list.Add(new LocationOption
                    {
                        Id = id,
                        Code = id.ToString(CultureInfo.InvariantCulture),
                        Name = name
                    });
                }

                return list;
            }
            catch
            {
                return null;
            }
        }

        private async Task<List<LocationOption>> FetchGhnWardsAsync(GhnConfig cfg, int districtId)
        {
            try
            {
                var payload = JsonConvert.SerializeObject(new { district_id = districtId });
                var body = await SendGhnRequestAsync(cfg, HttpMethod.Post, "/master-data/ward", payload, includeShopId: false).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(body)) return null;

                var json = JObject.Parse(body);
                if (json["code"]?.Value<int>() != 200) return null;

                var list = new List<LocationOption>();
                var data = json["data"] as JArray;
                if (data == null) return null;

                foreach (var item in data)
                {
                    var code = item["WardCode"]?.Value<string>()?.Trim();
                    var name = item["WardName"]?.Value<string>()?.Trim();
                    if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name)) continue;
                    if (IsTestLocationName(name)) continue;

                    int.TryParse(code, out int numericId);
                    list.Add(new LocationOption
                    {
                        Id = numericId,
                        Code = code,
                        Name = name
                    });
                }

                return list;
            }
            catch
            {
                return null;
            }
        }

        private async Task<GhnOriginInfo> ResolveGhnOriginAsync(GhnConfig cfg)
        {
            if (cfg.FromDistrictId.HasValue && cfg.FromDistrictId.Value > 0)
            {
                return new GhnOriginInfo
                {
                    DistrictId = cfg.FromDistrictId.Value,
                    WardCode = cfg.FromWardCode
                };
            }

            var cacheKey = $"{cfg.CachePrefix}:origin";
            var cached = GetFromCache<GhnOriginInfo>(cacheKey);
            if (cached != null && cached.DistrictId > 0)
            {
                return cached;
            }

            try
            {
                var shopPayload = JsonConvert.SerializeObject(new { offset = 0, limit = 50, client_phone = "" });
                var shopBody = await SendGhnRequestAsync(cfg, HttpMethod.Post, "/v2/shop/all", shopPayload, includeShopId: false).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(shopBody))
                {
                    var shopJson = JObject.Parse(shopBody);
                    var shops = shopJson["data"]?["shops"] as JArray;
                    if (shops != null)
                    {
                        var matched = shops.FirstOrDefault(s => (s["_id"]?.Value<int>() ?? 0) == cfg.ShopId) ?? shops.FirstOrDefault();
                        if (matched != null)
                        {
                            var districtId = matched["district_id"]?.Value<int>() ?? 0;
                            var wardCode = matched["ward_code"]?.Value<string>()?.Trim();
                            if (districtId > 0)
                            {
                                var origin = new GhnOriginInfo { DistrictId = districtId, WardCode = wardCode };
                                SetCache(cacheKey, origin, TimeSpan.FromHours(12));
                                return origin;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Fallback to master-data lookup below
            }

            try
            {
                var provinces = await FetchGhnProvincesAsync(cfg).ConfigureAwait(false);
                var hcm = provinces?.FirstOrDefault(p => NormalizeVietnamese(p.Name).Contains("ho chi minh"));
                if (hcm != null)
                {
                    var districts = await FetchGhnDistrictsAsync(cfg, hcm.Id).ConfigureAwait(false);
                    var tanPhu = districts?.FirstOrDefault(d => NormalizeVietnamese(d.Name).Contains("tan phu"));
                    if (tanPhu != null)
                    {
                        var wards = await FetchGhnWardsAsync(cfg, tanPhu.Id).ConfigureAwait(false);
                        var tayThanh = wards?.FirstOrDefault(w => NormalizeVietnamese(w.Name).Contains("tay thanh")) ?? wards?.FirstOrDefault();
                        var origin = new GhnOriginInfo
                        {
                            DistrictId = tanPhu.Id,
                            WardCode = tayThanh?.Code
                        };
                        SetCache(cacheKey, origin, TimeSpan.FromHours(12));
                        return origin;
                    }
                }
            }
            catch
            {
                // Ignore
            }

            return null;
        }

        private async Task<ShippingFeeResult> CalculateGhnFeeAsync(GhnConfig cfg, ShippingFeeRequest req, string mode, int weightGrams)
        {
            try
            {
                var origin = await ResolveGhnOriginAsync(cfg).ConfigureAwait(false);
                if (origin == null || origin.DistrictId <= 0)
                {
                    return null;
                }

                int toDistrictId = req.ToDistrictId.GetValueOrDefault();
                string toWardCode = req.ToWardCode.Trim();
                int insuranceBucket = (int)(Math.Round(Math.Min(5000000m, Math.Max(0m, req.OrderSubtotal)) / 100000m) * 100000m);

                var feeCacheKey = $"{cfg.CachePrefix}:fee:{origin.DistrictId}:{toDistrictId}:{toWardCode}:{mode}:{weightGrams}:{insuranceBucket}";
                var cachedResult = GetFromCache<ShippingFeeResult>(feeCacheKey);
                if (cachedResult != null)
                {
                    return cachedResult;
                }

                // Step 1: Query available services
                var availPayload = JsonConvert.SerializeObject(new
                {
                    shop_id = cfg.ShopId,
                    from_district = origin.DistrictId,
                    to_district = toDistrictId
                });
                var availBody = await SendGhnRequestAsync(cfg, HttpMethod.Post, "/v2/shipping-order/available-services", availPayload, includeShopId: false).ConfigureAwait(false);

                int? selectedServiceId = null;
                int selectedServiceTypeId = mode == "express" ? 1 : 2;
                string selectedServiceName = mode == "express" ? "Giao nhanh GHN" : "Giao tiêu chuẩn GHN";

                if (!string.IsNullOrWhiteSpace(availBody))
                {
                    var availJson = JObject.Parse(availBody);
                    var services = availJson["data"] as JArray;
                    if (services != null && services.Count > 0)
                    {
                        JToken chosen = null;
                        if (mode == "express")
                        {
                            chosen = services.FirstOrDefault(s => (s["service_type_id"]?.Value<int>() ?? 0) == 1)
                                ?? services.FirstOrDefault(s =>
                                {
                                    var sn = NormalizeVietnamese(s["short_name"]?.Value<string>());
                                    return sn.Contains("nhanh") || sn.Contains("express");
                                })
                                ?? services.FirstOrDefault();
                        }
                        else
                        {
                            chosen = services.FirstOrDefault(s => (s["service_type_id"]?.Value<int>() ?? 0) == 2)
                                ?? services.FirstOrDefault(s =>
                                {
                                    var sn = NormalizeVietnamese(s["short_name"]?.Value<string>());
                                    return sn.Contains("chuan") || sn.Contains("nhe") || sn.Contains("thuong mai");
                                })
                                ?? services.FirstOrDefault();
                        }

                        if (chosen != null)
                        {
                            selectedServiceId = chosen["service_id"]?.Value<int>();
                            selectedServiceTypeId = chosen["service_type_id"]?.Value<int>() ?? selectedServiceTypeId;
                            var shortName = chosen["short_name"]?.Value<string>()?.Trim();
                            if (!string.IsNullOrWhiteSpace(shortName))
                            {
                                selectedServiceName = $"GHN - {shortName}";
                            }
                        }
                    }
                }

                // Step 2: Calculate shipping fee
                var feePayloadObj = new Dictionary<string, object>
                {
                    ["from_district_id"] = origin.DistrictId,
                    ["service_type_id"] = selectedServiceTypeId,
                    ["to_district_id"] = toDistrictId,
                    ["to_ward_code"] = toWardCode,
                    ["weight"] = weightGrams,
                    ["length"] = 25,
                    ["width"] = 20,
                    ["height"] = 10,
                    ["insurance_value"] = insuranceBucket,
                    ["coupon"] = null
                };

                if (!string.IsNullOrWhiteSpace(origin.WardCode))
                {
                    feePayloadObj["from_ward_code"] = origin.WardCode;
                }

                if (selectedServiceId.HasValue && selectedServiceId.Value > 0)
                {
                    feePayloadObj["service_id"] = selectedServiceId.Value;
                }

                var feePayload = JsonConvert.SerializeObject(feePayloadObj);
                var feeBody = await SendGhnRequestAsync(cfg, HttpMethod.Post, "/v2/shipping-order/fee", feePayload, includeShopId: true).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(feeBody))
                {
                    return null;
                }

                var feeJson = JObject.Parse(feeBody);
                if (feeJson["code"]?.Value<int>() != 200)
                {
                    return null;
                }

                var totalFee = feeJson["data"]?["total"]?.Value<decimal>() ?? 0m;
                if (totalFee <= 0m)
                {
                    return null;
                }

                // Step 3: Best-effort leadtime lookup
                DateTime? expectedDate = null;
                string estimatedText = mode == "express" ? "1 - 2 ngày làm việc" : "2 - 4 ngày làm việc";
                try
                {
                    if (selectedServiceId.HasValue && selectedServiceId.Value > 0 && !string.IsNullOrWhiteSpace(origin.WardCode))
                    {
                        var leadPayload = JsonConvert.SerializeObject(new
                        {
                            from_district_id = origin.DistrictId,
                            from_ward_code = origin.WardCode,
                            to_district_id = toDistrictId,
                            to_ward_code = toWardCode,
                            service_id = selectedServiceId.Value
                        });
                        var leadBody = await SendGhnRequestAsync(cfg, HttpMethod.Post, "/v2/shipping-order/leadtime", leadPayload, includeShopId: true).ConfigureAwait(false);
                        if (!string.IsNullOrWhiteSpace(leadBody))
                        {
                            var leadJson = JObject.Parse(leadBody);
                            var unixSeconds = leadJson["data"]?["leadtime"]?.Value<long>() ?? 0;
                            if (unixSeconds > 0)
                            {
                                var utcDate = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;
                                var vnDate = utcDate.AddHours(7);
                                expectedDate = vnDate;
                                estimatedText = $"Dự kiến giao {vnDate:dd/MM/yyyy}";
                            }
                        }
                    }
                }
                catch
                {
                    // Leadtime lookup is best-effort only
                }

                var result = new ShippingFeeResult
                {
                    Fee = totalFee,
                    WeightGrams = weightGrams,
                    Provider = "GHN",
                    ServiceName = selectedServiceName,
                    EstimatedDeliveryText = estimatedText,
                    ExpectedDeliveryDate = expectedDate,
                    IsFallback = false,
                    Note = $"Tính phí trực tiếp từ GHN (kho {cfg.OriginDistrict}, {cfg.OriginProvince})"
                };

                SetCache(feeCacheKey, result, TimeSpan.FromMinutes(10));
                return result;
            }
            catch
            {
                return null;
            }
        }

        private async Task<string> SendGhnRequestAsync(GhnConfig cfg, HttpMethod method, string relativePath, string jsonBody, bool includeShopId)
        {
            using (var req = new HttpRequestMessage(method, cfg.BaseUrl + relativePath))
            {
                req.Headers.TryAddWithoutValidation("Token", cfg.Token);
                if (includeShopId && cfg.ShopId > 0)
                {
                    req.Headers.TryAddWithoutValidation("ShopId", cfg.ShopId.ToString(CultureInfo.InvariantCulture));
                }

                if (jsonBody != null)
                {
                    req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                }

                using (var resp = await _httpClient.SendAsync(req).ConfigureAwait(false))
                {
                    var bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                    var content = Encoding.UTF8.GetString(bytes);
                    return resp.IsSuccessStatusCode ? content : null;
                }
            }
        }

        #endregion

        #region Vietnam OpenAPI Master Data Fallback

        private async Task<List<LocationOption>> FetchOpenApiProvincesAsync()
        {
            try
            {
                var content = await GetUtf8Async($"{VietnamOpenApiBaseUrl}/p/").ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(content)) return null;

                var arr = JArray.Parse(content);
                var list = new List<LocationOption>();
                foreach (var item in arr)
                {
                    var code = item["code"]?.Value<int>() ?? 0;
                    var name = item["name"]?.Value<string>()?.Trim();
                    if (code <= 0 || string.IsNullOrWhiteSpace(name)) continue;

                    list.Add(new LocationOption
                    {
                        Id = code,
                        Code = code.ToString(CultureInfo.InvariantCulture),
                        Name = name
                    });
                }

                return list;
            }
            catch
            {
                return null;
            }
        }

        private async Task<List<LocationOption>> FetchOpenApiDistrictsAsync(int provinceId)
        {
            try
            {
                var content = await GetUtf8Async($"{VietnamOpenApiBaseUrl}/p/{provinceId}?depth=2").ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(content)) return null;

                var obj = JObject.Parse(content);
                var districts = obj["districts"] as JArray;
                if (districts == null) return null;

                var list = new List<LocationOption>();
                foreach (var item in districts)
                {
                    var code = item["code"]?.Value<int>() ?? 0;
                    var name = item["name"]?.Value<string>()?.Trim();
                    if (code <= 0 || string.IsNullOrWhiteSpace(name)) continue;

                    list.Add(new LocationOption
                    {
                        Id = code,
                        Code = code.ToString(CultureInfo.InvariantCulture),
                        Name = name
                    });
                }

                return list;
            }
            catch
            {
                return null;
            }
        }

        private async Task<List<LocationOption>> FetchOpenApiWardsAsync(int districtId)
        {
            try
            {
                var content = await GetUtf8Async($"{VietnamOpenApiBaseUrl}/d/{districtId}?depth=2").ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(content)) return null;

                var obj = JObject.Parse(content);
                var wards = obj["wards"] as JArray;
                if (wards == null) return null;

                var list = new List<LocationOption>();
                foreach (var item in wards)
                {
                    var code = item["code"]?.Value<int>() ?? 0;
                    var name = item["name"]?.Value<string>()?.Trim();
                    if (code <= 0 || string.IsNullOrWhiteSpace(name)) continue;

                    list.Add(new LocationOption
                    {
                        Id = code,
                        Code = code.ToString(CultureInfo.InvariantCulture),
                        Name = name
                    });
                }

                return list;
            }
            catch
            {
                return null;
            }
        }

        private async Task<string> GetUtf8Async(string url)
        {
            using (var resp = await _httpClient.GetAsync(url).ConfigureAwait(false))
            {
                if (!resp.IsSuccessStatusCode) return null;
                var bytes = await resp.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                return Encoding.UTF8.GetString(bytes);
            }
        }

        #endregion

        #region Internal Regional Pricing Fallback

        private ShippingFeeResult CalculateFallbackFee(ShippingFeeRequest req, string mode, int weightGrams, GhnConfig cfg, bool isGhnFallback)
        {
            var isExpress = mode == "express";
            var normProvince = NormalizeVietnamese(req.ToProvinceName);
            var normDistrict = NormalizeVietnamese(req.ToDistrictName);

            decimal baseFee;
            string estText;
            int minDays;
            string zoneLabel;

            if (string.IsNullOrWhiteSpace(normProvince))
            {
                baseFee = isExpress ? 45000m : 30000m;
                estText = isExpress ? "1 - 2 ngày" : "2 - 4 ngày";
                minDays = isExpress ? 1 : 3;
                zoneLabel = "Mức ước tính tiêu chuẩn";
            }
            else if (normProvince.Contains("ho chi minh") || normProvince == "hcm" || normProvince == "tphcm" || normProvince == "tp hcm")
            {
                if (IsAdjacentHcmcDistrict(normDistrict))
                {
                    baseFee = isExpress ? 30000m : 18000m;
                    estText = isExpress ? "Trong ngày (24h)" : "1 ngày";
                    minDays = isExpress ? 0 : 1;
                    zoneLabel = "Nội vùng Tân Phú & lân cận";
                }
                else if (IsSuburbanHcmcDistrict(normDistrict))
                {
                    baseFee = isExpress ? 42000m : 28000m;
                    estText = isExpress ? "1 ngày" : "1 - 2 ngày";
                    minDays = isExpress ? 1 : 2;
                    zoneLabel = "Ngoại thành TP.HCM";
                }
                else
                {
                    baseFee = isExpress ? 35000m : 22000m;
                    estText = isExpress ? "Trong ngày (24h)" : "1 - 2 ngày";
                    minDays = isExpress ? 0 : 1;
                    zoneLabel = "Nội thành TP.HCM";
                }
            }
            else if (IsSouthernProvince(normProvince))
            {
                baseFee = isExpress ? 48000m : 32000m;
                estText = isExpress ? "1 - 2 ngày" : "2 - 3 ngày";
                minDays = isExpress ? 1 : 2;
                zoneLabel = "Đông & Tây Nam Bộ";
            }
            else if (IsCentralAndHighlandsProvince(normProvince))
            {
                baseFee = isExpress ? 55000m : 38000m;
                estText = isExpress ? "2 ngày" : "3 - 4 ngày";
                minDays = isExpress ? 2 : 3;
                zoneLabel = "Miền Trung & Tây Nguyên";
            }
            else if (normProvince.Contains("ha noi") || normProvince.Contains("hai phong"))
            {
                if (IsSuburbanHnHpDistrict(normDistrict))
                {
                    baseFee = isExpress ? 60000m : 42000m;
                    estText = isExpress ? "2 - 3 ngày" : "3 - 5 ngày";
                    minDays = isExpress ? 2 : 4;
                    zoneLabel = "Ngoại thành Hà Nội / Hải Phòng";
                }
                else
                {
                    baseFee = isExpress ? 55000m : 38000m;
                    estText = isExpress ? "2 ngày" : "3 - 4 ngày";
                    minDays = isExpress ? 2 : 3;
                    zoneLabel = "Nội thành Hà Nội / Hải Phòng";
                }
            }
            else
            {
                baseFee = isExpress ? 60000m : 42000m;
                estText = isExpress ? "2 - 3 ngày" : "3 - 5 ngày";
                minDays = isExpress ? 2 : 4;
                zoneLabel = "Khu vực Miền Bắc";
            }

            decimal weightSurcharge = weightGrams > 1000
                ? (decimal)Math.Ceiling((weightGrams - 1000) / 500.0) * 4000m
                : 0m;

            var totalFee = baseFee + weightSurcharge;
            var expectedDate = DateTime.UtcNow.AddHours(7).Date.AddDays(minDays);

            return new ShippingFeeResult
            {
                Fee = totalFee,
                WeightGrams = weightGrams,
                Provider = "Fallback",
                ServiceName = isExpress ? $"Giao nhanh ({zoneLabel})" : $"Giao tiêu chuẩn ({zoneLabel})",
                EstimatedDeliveryText = estText,
                ExpectedDeliveryDate = expectedDate,
                IsFallback = true,
                Note = isGhnFallback
                    ? $"Đang dùng bảng giá dự phòng ({zoneLabel}) từ {cfg.OriginDistrict}, {cfg.OriginProvince}"
                    : $"Bảng giá khu vực ({zoneLabel}) từ {cfg.OriginDistrict}, {cfg.OriginProvince}"
            };
        }

        private static bool IsAdjacentHcmcDistrict(string normDistrict)
        {
            if (string.IsNullOrWhiteSpace(normDistrict)) return false;
            return normDistrict.Contains("tan phu")
                || normDistrict.Contains("tan binh")
                || normDistrict.Contains("binh tan")
                || normDistrict.Contains("quan 11") || normDistrict == "11"
                || normDistrict.Contains("quan 6") || normDistrict == "6"
                || normDistrict.Contains("quan 10") || normDistrict == "10"
                || normDistrict.Contains("quan 12") || normDistrict == "12";
        }

        private static bool IsSuburbanHcmcDistrict(string normDistrict)
        {
            if (string.IsNullOrWhiteSpace(normDistrict)) return false;
            return normDistrict.Contains("binh chanh")
                || normDistrict.Contains("hoc mon")
                || normDistrict.Contains("cu chi")
                || normDistrict.Contains("nha be")
                || normDistrict.Contains("can gio");
        }

        private static bool IsSouthernProvince(string normProvince)
        {
            string[] tokens =
            {
                "binh duong", "dong nai", "long an", "tay ninh", "ba ria", "vung tau", "binh phuoc",
                "tien giang", "ben tre", "vinh long", "can tho", "dong thap", "an giang",
                "kien giang", "hau giang", "soc trang", "tra vinh", "bac lieu", "ca mau"
            };
            return tokens.Any(t => normProvince.Contains(t));
        }

        private static bool IsCentralAndHighlandsProvince(string normProvince)
        {
            string[] tokens =
            {
                "da nang", "khanh hoa", "lam dong", "dak lak", "gia lai", "kon tum", "dak nong",
                "binh thuan", "ninh thuan", "phu yen", "binh dinh", "quang ngai", "quang nam",
                "thua thien hue", "hue", "quang tri", "quang binh", "ha tinh", "nghe an", "thanh hoa"
            };
            return tokens.Any(t => normProvince.Contains(t));
        }

        private static bool IsSuburbanHnHpDistrict(string normDistrict)
        {
            if (string.IsNullOrWhiteSpace(normDistrict)) return false;
            string[] suburbanTokens =
            {
                "son tay", "ba vi", "phuc tho", "dan phuong", "hoai duc", "quoc oai", "thach that",
                "chuong my", "thanh oai", "thuong tin", "phu xuyen", "ung hoa", "my duc",
                "soc son", "dong anh", "gia lam", "thanh tri", "me linh",
                "an duong", "an lao", "kien thuy", "thuy nguyen", "tien lang", "vinh bao", "cat hai", "bach long vi"
            };
            return suburbanTokens.Any(t => normDistrict.Contains(t));
        }

        #endregion

        #region Static Emergency Fallback Data

        private static List<LocationOption> GetStaticProvinces()
        {
            return new List<LocationOption>
            {
                new LocationOption { Id = 79, Code = "79", Name = "Thành phố Hồ Chí Minh" },
                new LocationOption { Id = 1, Code = "1", Name = "Thành phố Hà Nội" },
                new LocationOption { Id = 48, Code = "48", Name = "Thành phố Đà Nẵng" },
                new LocationOption { Id = 92, Code = "92", Name = "Thành phố Cần Thơ" },
                new LocationOption { Id = 31, Code = "31", Name = "Thành phố Hải Phòng" },
                new LocationOption { Id = 89, Code = "89", Name = "Tỉnh An Giang" },
                new LocationOption { Id = 77, Code = "77", Name = "Tỉnh Bà Rịa - Vũng Tàu" },
                new LocationOption { Id = 24, Code = "24", Name = "Tỉnh Bắc Giang" },
                new LocationOption { Id = 6, Code = "6", Name = "Tỉnh Bắc Kạn" },
                new LocationOption { Id = 95, Code = "95", Name = "Tỉnh Bạc Liêu" },
                new LocationOption { Id = 27, Code = "27", Name = "Tỉnh Bắc Ninh" },
                new LocationOption { Id = 83, Code = "83", Name = "Tỉnh Bến Tre" },
                new LocationOption { Id = 52, Code = "52", Name = "Tỉnh Bình Định" },
                new LocationOption { Id = 74, Code = "74", Name = "Tỉnh Bình Dương" },
                new LocationOption { Id = 70, Code = "70", Name = "Tỉnh Bình Phước" },
                new LocationOption { Id = 60, Code = "60", Name = "Tỉnh Bình Thuận" },
                new LocationOption { Id = 96, Code = "96", Name = "Tỉnh Cà Mau" },
                new LocationOption { Id = 4, Code = "4", Name = "Tỉnh Cao Bằng" },
                new LocationOption { Id = 66, Code = "66", Name = "Tỉnh Đắk Lắk" },
                new LocationOption { Id = 67, Code = "67", Name = "Tỉnh Đắk Nông" },
                new LocationOption { Id = 11, Code = "11", Name = "Tỉnh Điện Biên" },
                new LocationOption { Id = 75, Code = "75", Name = "Tỉnh Đồng Nai" },
                new LocationOption { Id = 87, Code = "87", Name = "Tỉnh Đồng Tháp" },
                new LocationOption { Id = 64, Code = "64", Name = "Tỉnh Gia Lai" },
                new LocationOption { Id = 2, Code = "2", Name = "Tỉnh Hà Giang" },
                new LocationOption { Id = 35, Code = "35", Name = "Tỉnh Hà Nam" },
                new LocationOption { Id = 42, Code = "42", Name = "Tỉnh Hà Tĩnh" },
                new LocationOption { Id = 30, Code = "30", Name = "Tỉnh Hải Dương" },
                new LocationOption { Id = 93, Code = "93", Name = "Tỉnh Hậu Giang" },
                new LocationOption { Id = 17, Code = "17", Name = "Tỉnh Hòa Bình" },
                new LocationOption { Id = 33, Code = "33", Name = "Tỉnh Hưng Yên" },
                new LocationOption { Id = 56, Code = "56", Name = "Tỉnh Khánh Hòa" },
                new LocationOption { Id = 91, Code = "91", Name = "Tỉnh Kiên Giang" },
                new LocationOption { Id = 62, Code = "62", Name = "Tỉnh Kon Tum" },
                new LocationOption { Id = 12, Code = "12", Name = "Tỉnh Lai Châu" },
                new LocationOption { Id = 68, Code = "68", Name = "Tỉnh Lâm Đồng" },
                new LocationOption { Id = 20, Code = "20", Name = "Tỉnh Lạng Sơn" },
                new LocationOption { Id = 10, Code = "10", Name = "Tỉnh Lào Cai" },
                new LocationOption { Id = 80, Code = "80", Name = "Tỉnh Long An" },
                new LocationOption { Id = 36, Code = "36", Name = "Tỉnh Nam Định" },
                new LocationOption { Id = 40, Code = "40", Name = "Tỉnh Nghệ An" },
                new LocationOption { Id = 37, Code = "37", Name = "Tỉnh Ninh Bình" },
                new LocationOption { Id = 58, Code = "58", Name = "Tỉnh Ninh Thuận" },
                new LocationOption { Id = 25, Code = "25", Name = "Tỉnh Phú Thọ" },
                new LocationOption { Id = 54, Code = "54", Name = "Tỉnh Phú Yên" },
                new LocationOption { Id = 44, Code = "44", Name = "Tỉnh Quảng Bình" },
                new LocationOption { Id = 49, Code = "49", Name = "Tỉnh Quảng Nam" },
                new LocationOption { Id = 51, Code = "51", Name = "Tỉnh Quảng Ngãi" },
                new LocationOption { Id = 22, Code = "22", Name = "Tỉnh Quảng Ninh" },
                new LocationOption { Id = 45, Code = "45", Name = "Tỉnh Quảng Trị" },
                new LocationOption { Id = 94, Code = "94", Name = "Tỉnh Sóc Trăng" },
                new LocationOption { Id = 14, Code = "14", Name = "Tỉnh Sơn La" },
                new LocationOption { Id = 72, Code = "72", Name = "Tỉnh Tây Ninh" },
                new LocationOption { Id = 34, Code = "34", Name = "Tỉnh Thái Bình" },
                new LocationOption { Id = 19, Code = "19", Name = "Tỉnh Thái Nguyên" },
                new LocationOption { Id = 38, Code = "38", Name = "Tỉnh Thanh Hóa" },
                new LocationOption { Id = 46, Code = "46", Name = "Tỉnh Thừa Thiên Huế" },
                new LocationOption { Id = 82, Code = "82", Name = "Tỉnh Tiền Giang" },
                new LocationOption { Id = 84, Code = "84", Name = "Tỉnh Trà Vinh" },
                new LocationOption { Id = 8, Code = "8", Name = "Tỉnh Tuyên Quang" },
                new LocationOption { Id = 86, Code = "86", Name = "Tỉnh Vĩnh Long" },
                new LocationOption { Id = 26, Code = "26", Name = "Tỉnh Vĩnh Phúc" },
                new LocationOption { Id = 15, Code = "15", Name = "Tỉnh Yên Bái" }
            };
        }

        private static List<LocationOption> GetStaticDistricts(int provinceId)
        {
            switch (provinceId)
            {
                case 79:
                    return new List<LocationOption>
                    {
                        new LocationOption { Id = 767, Code = "767", Name = "Quận Tân Phú" },
                        new LocationOption { Id = 766, Code = "766", Name = "Quận Tân Bình" },
                        new LocationOption { Id = 777, Code = "777", Name = "Quận Bình Tân" },
                        new LocationOption { Id = 760, Code = "760", Name = "Quận 1" },
                        new LocationOption { Id = 770, Code = "770", Name = "Quận 3" },
                        new LocationOption { Id = 773, Code = "773", Name = "Quận 4" },
                        new LocationOption { Id = 774, Code = "774", Name = "Quận 5" },
                        new LocationOption { Id = 775, Code = "775", Name = "Quận 6" },
                        new LocationOption { Id = 778, Code = "778", Name = "Quận 7" },
                        new LocationOption { Id = 776, Code = "776", Name = "Quận 8" },
                        new LocationOption { Id = 771, Code = "771", Name = "Quận 10" },
                        new LocationOption { Id = 772, Code = "772", Name = "Quận 11" },
                        new LocationOption { Id = 761, Code = "761", Name = "Quận 12" },
                        new LocationOption { Id = 765, Code = "765", Name = "Quận Bình Thạnh" },
                        new LocationOption { Id = 764, Code = "764", Name = "Quận Gò Vấp" },
                        new LocationOption { Id = 768, Code = "768", Name = "Quận Phú Nhuận" },
                        new LocationOption { Id = 769, Code = "769", Name = "Thành phố Thủ Đức" },
                        new LocationOption { Id = 785, Code = "785", Name = "Huyện Bình Chánh" },
                        new LocationOption { Id = 784, Code = "784", Name = "Huyện Hóc Môn" },
                        new LocationOption { Id = 783, Code = "783", Name = "Huyện Củ Chi" },
                        new LocationOption { Id = 786, Code = "786", Name = "Huyện Nhà Bè" },
                        new LocationOption { Id = 787, Code = "787", Name = "Huyện Cần Giờ" }
                    };
                case 1:
                    return new List<LocationOption>
                    {
                        new LocationOption { Id = 1, Code = "1", Name = "Quận Ba Đình" },
                        new LocationOption { Id = 2, Code = "2", Name = "Quận Hoàn Kiếm" },
                        new LocationOption { Id = 5, Code = "5", Name = "Quận Cầu Giấy" },
                        new LocationOption { Id = 6, Code = "6", Name = "Quận Đống Đa" },
                        new LocationOption { Id = 7, Code = "7", Name = "Quận Hai Bà Trưng" },
                        new LocationOption { Id = 9, Code = "9", Name = "Quận Thanh Xuân" },
                        new LocationOption { Id = 268, Code = "268", Name = "Quận Hà Đông" }
                    };
                case 48:
                    return new List<LocationOption>
                    {
                        new LocationOption { Id = 492, Code = "492", Name = "Quận Hải Châu" },
                        new LocationOption { Id = 491, Code = "491", Name = "Quận Thanh Khê" },
                        new LocationOption { Id = 493, Code = "493", Name = "Quận Sơn Trà" },
                        new LocationOption { Id = 494, Code = "494", Name = "Quận Ngũ Hành Sơn" },
                        new LocationOption { Id = 490, Code = "490", Name = "Quận Liên Chiểu" },
                        new LocationOption { Id = 495, Code = "495", Name = "Quận Cẩm Lệ" }
                    };
                case 74:
                    return new List<LocationOption>
                    {
                        new LocationOption { Id = 718, Code = "718", Name = "Thành phố Thủ Dầu Một" },
                        new LocationOption { Id = 724, Code = "724", Name = "Thành phố Dĩ An" },
                        new LocationOption { Id = 725, Code = "725", Name = "Thành phố Thuận An" },
                        new LocationOption { Id = 723, Code = "723", Name = "Thành phố Tân Uyên" }
                    };
                case 75:
                    return new List<LocationOption>
                    {
                        new LocationOption { Id = 731, Code = "731", Name = "Thành phố Biên Hòa" },
                        new LocationOption { Id = 732, Code = "732", Name = "Thành phố Long Khánh" },
                        new LocationOption { Id = 740, Code = "740", Name = "Huyện Long Thành" },
                        new LocationOption { Id = 742, Code = "742", Name = "Huyện Nhơn Trạch" }
                    };
                case 92:
                    return new List<LocationOption>
                    {
                        new LocationOption { Id = 916, Code = "916", Name = "Quận Ninh Kiều" },
                        new LocationOption { Id = 918, Code = "918", Name = "Quận Bình Thủy" },
                        new LocationOption { Id = 919, Code = "919", Name = "Quận Cái Răng" }
                    };
                default:
                    return new List<LocationOption>
                    {
                        new LocationOption { Id = provinceId * 10 + 1, Code = (provinceId * 10 + 1).ToString(CultureInfo.InvariantCulture), Name = "Khu vực trung tâm" }
                    };
            }
        }

        private static List<LocationOption> GetStaticWards(int districtId)
        {
            if (districtId == 767)
            {
                return new List<LocationOption>
                {
                    new LocationOption { Id = 27013, Code = "27013", Name = "Phường Tây Thạnh" },
                    new LocationOption { Id = 27010, Code = "27010", Name = "Phường Tân Sơn Nhì" },
                    new LocationOption { Id = 27016, Code = "27016", Name = "Phường Sơn Kỳ" },
                    new LocationOption { Id = 27019, Code = "27019", Name = "Phường Tân Quý" },
                    new LocationOption { Id = 27022, Code = "27022", Name = "Phường Tân Thành" },
                    new LocationOption { Id = 27025, Code = "27025", Name = "Phường Phú Thọ Hòa" },
                    new LocationOption { Id = 27028, Code = "27028", Name = "Phường Phú Thạnh" },
                    new LocationOption { Id = 27031, Code = "27031", Name = "Phường Phú Trung" },
                    new LocationOption { Id = 27034, Code = "27034", Name = "Phường Hòa Thạnh" },
                    new LocationOption { Id = 27037, Code = "27037", Name = "Phường Hiệp Tân" },
                    new LocationOption { Id = 27040, Code = "27040", Name = "Phường Tân Thới Hòa" }
                };
            }

            return new List<LocationOption>
            {
                new LocationOption { Id = districtId * 10 + 1, Code = (districtId * 10 + 1).ToString(CultureInfo.InvariantCulture), Name = "Phường/Xã trung tâm" }
            };
        }

        #endregion

        #region Helpers

        private static string NormalizeDeliveryMode(string mode)
        {
            if (!string.IsNullOrWhiteSpace(mode) && mode.Trim().Equals("express", StringComparison.OrdinalIgnoreCase))
            {
                return "express";
            }
            return "standard";
        }

        private static bool IsTestLocationName(string name)
        {
            var norm = NormalizeVietnamese(name);
            return norm.Contains("test") || norm.Contains("demo") || norm.Contains("ha noi 02");
        }

        private static List<LocationOption> SortProvinces(List<LocationOption> provinces)
        {
            if (provinces == null) return new List<LocationOption>();

            return provinces
                .Where(p => p != null && !string.IsNullOrWhiteSpace(p.Name))
                .GroupBy(p => p.Id)
                .Select(g => g.First())
                .OrderBy(p => GetProvinceSortOrder(p.Name))
                .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        private static int GetProvinceSortOrder(string name)
        {
            var norm = NormalizeVietnamese(name);
            if (norm.Contains("ho chi minh")) return 0;
            if (norm.Contains("ha noi")) return 1;
            if (norm.Contains("da nang")) return 2;
            return 10;
        }

        public static string NormalizeVietnamese(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;

            var replaced = input.Replace('đ', 'd').Replace('Đ', 'D').Trim().ToLowerInvariant();
            var decomposed = replaced.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);

            foreach (var ch in decomposed)
            {
                var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(ch);
                }
            }

            var plain = sb.ToString().Normalize(NormalizationForm.FormC);
            plain = Regex.Replace(plain, @"[^\w\s]", " ");
            plain = Regex.Replace(plain, @"\s+", " ").Trim();
            return plain;
        }

        private static T RunSync<T>(Func<Task<T>> asyncFunc)
        {
            return Task.Run(asyncFunc).GetAwaiter().GetResult();
        }

        private static T GetFromCache<T>(string key) where T : class
        {
            try
            {
                return HttpRuntime.Cache.Get(key) as T;
            }
            catch
            {
                return null;
            }
        }

        private static void SetCache(string key, object value, TimeSpan ttl)
        {
            if (value == null) return;
            try
            {
                HttpRuntime.Cache.Insert(
                    key,
                    value,
                    null,
                    DateTime.UtcNow.Add(ttl),
                    Cache.NoSlidingExpiration);
            }
            catch
            {
                // Cache failures are non-fatal
            }
        }

        #endregion
    }
}
