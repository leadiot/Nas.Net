using System.Text.Json;
using System.Web;

namespace Com.Scm.Nas.Geo
{
    /// <summary>
    /// 百度地图逆地理编码客户端，通过经纬度查询结构化地址信息。
    /// API文档: https://lbs.baidu.com/docs/webapi?title=reverse_geocoding/guide/webservice-geocoding-abroad-base
    /// </summary>
    public class BaiduGeocoder : IGeocoder
    {
        private const string REGEO_URL = "https://api.map.baidu.com/reverse_geocoding/v3/";

        private readonly string _ak;
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;

        /// <summary>
        /// 请求超时时间（秒）
        /// </summary>
        public int TimeoutSeconds { get; set; } = 5;

        /// <summary>
        /// 输入坐标类型：wgs84ll（默认，GPS原始坐标）/ gcj02ll（国测局坐标）/ bd09ll（百度坐标）
        /// </summary>
        public string CoordType { get; set; } = "wgs84ll";

        /// <summary>
        /// 是否返回 POI 扩展信息
        /// </summary>
        public bool ExtensionsPoi { get; set; } = false;

        /// <summary>
        /// 创建百度逆地理编码客户端
        /// </summary>
        /// <param name="ak">百度地图开放平台 AK（访问令牌）</param>
        /// <param name="httpClient">可选，外部传入的HttpClient（不传入则内部创建）</param>
        public BaiduGeocoder(string ak, HttpClient httpClient = null)
        {
            if (string.IsNullOrEmpty(ak))
                throw new ArgumentException("百度地图AK不能为空", nameof(ak));

            _ak = ak;

            if (httpClient != null)
            {
                _httpClient = httpClient;
                _ownsHttpClient = false;
            }
            else
            {
                _httpClient = new HttpClient();
                _ownsHttpClient = true;
            }
        }

        /// <summary>
        /// 逆地理编码（百度专有）：返回完整结果对象，包含 POI 等扩展信息
        /// </summary>
        public async Task<BaiduRegeoResult> ReverseGeocodeDetailAsync(
            double longitude,
            double latitude,
            bool extensionsPoi = false,
            CancellationToken cancellationToken = default)
        {
            // 百度 location 参数：纬度在前，经度在后
            var location = $"{latitude:F6},{longitude:F6}";

            var query = HttpUtility.ParseQueryString(string.Empty);
            query["ak"] = _ak;
            query["output"] = "json";
            query["coordtype"] = CoordType;
            query["location"] = location;

            if (extensionsPoi || ExtensionsPoi)
            {
                query["extensions_poi"] = "1";
                query["sort_strategy"] = "distance";
                query["entire_poi"] = "1";
            }

            var url = $"{REGEO_URL}?{query}";

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

                var response = await _httpClient.GetAsync(url, cts.Token);
                if (!response.IsSuccessStatusCode)
                    return null;

                var json = await response.Content.ReadAsStringAsync(cts.Token);
                var result = JsonSerializer.Deserialize<BaiduRegeoResult>(json);

                if (result?.Status != 0)
                    return null;

                return result;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 逆地理编码并映射为 GpsData（实现 IGeocoder 接口）
        /// </summary>
        public async Task<GpsData> ReverseGeocodeAsync(
            double longitude,
            double latitude,
            CancellationToken cancellationToken = default)
        {
            var gps = new GpsData
            {
                Longitude = longitude,
                Latitude = latitude,
                LatitudeRef = latitude >= 0 ? "N" : "S",
                LongitudeRef = longitude >= 0 ? "E" : "W"
            };

            var result = await ReverseGeocodeDetailAsync(longitude, latitude, false, cancellationToken);
            if (result?.Result == null)
                return gps;

            gps.Location = result.Result.FormattedAddress;

            var addr = result.Result.AddressComponent;
            if (addr != null)
            {
                gps.Country = addr.Country;
                gps.Province = addr.Province;
                // 直辖市 city 字段可能与 province 相同，缺失时回退到 province
                gps.City = string.IsNullOrEmpty(addr.City) ? addr.Province : addr.City;

                // 组合街道与门牌号
                if (!string.IsNullOrEmpty(addr.Street))
                {
                    gps.Address = string.IsNullOrEmpty(addr.StreetNumber)
                        ? addr.Street
                        : $"{addr.Street}{addr.StreetNumber}号";
                }
                else if (!string.IsNullOrEmpty(addr.Town))
                {
                    gps.Address = addr.Town;
                }
            }

            return gps;
        }

        public void Dispose()
        {
            if (_ownsHttpClient)
            {
                _httpClient?.Dispose();
            }
        }
    }
}
