using System.Text.Json;
using System.Web;

namespace Com.Scm.Nas.Geo
{
    /// <summary>
    /// 高德地图逆地理编码客户端，通过经纬度查询结构化地址信息。
    /// API文档: https://lbs.amap.com/api/webservice/guide/api/georegeo
    /// </summary>
    public class AmapGeocoder : IGeocoder
    {
        private const string REGEO_URL = "https://restapi.amap.com/v3/geocode/regeo";

        private readonly string _key;
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;

        /// <summary>
        /// 请求超时时间（秒）
        /// </summary>
        public int TimeoutSeconds { get; set; } = 5;

        /// <summary>
        /// 创建高德逆地理编码客户端
        /// </summary>
        /// <param name="key">高德Web服务API密钥</param>
        /// <param name="httpClient">可选，外部传入的HttpClient（不传入则内部创建）</param>
        public AmapGeocoder(string key, HttpClient httpClient = null)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("高德API密钥不能为空", nameof(key));

            _key = key;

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
        /// 逆地理编码（高德专有）：返回完整结果对象，支持 extensions 和 radius 参数
        /// </summary>
        public async Task<AmapRegeoResult> ReverseGeocodeDetailAsync(
            double longitude,
            double latitude,
            string extensions = "base",
            int radius = 1000,
            CancellationToken cancellationToken = default)
        {
            // 经度在前，纬度在后，小数点后不超过6位
            var location = $"{longitude:F6},{latitude:F6}";

            var query = HttpUtility.ParseQueryString(string.Empty);
            query["key"] = _key;
            query["location"] = location;
            query["extensions"] = extensions;
            query["radius"] = radius.ToString();
            query["output"] = "JSON";

            var url = $"{REGEO_URL}?{query}";

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

                var response = await _httpClient.GetAsync(url, cts.Token);
                if (!response.IsSuccessStatusCode)
                    return null;

                var json = await response.Content.ReadAsStringAsync(cts.Token);
                var result = JsonSerializer.Deserialize<AmapRegeoResult>(json);

                if (result?.Status != "1")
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

            var result = await ReverseGeocodeDetailAsync(longitude, latitude, "base", 1000, cancellationToken);
            if (result?.Regeocode == null)
                return gps;

            var addr = result.Regeocode.AddressComponent;
            gps.Location = result.Regeocode.FormattedAddress;

            if (addr != null)
            {
                gps.Country = addr.Country;
                gps.Province = addr.Province;
                gps.City = addr.CityName;
                gps.Address = addr.Township;

                // 补充街道门牌信息
                if (addr.StreetNumber != null && !string.IsNullOrEmpty(addr.StreetNumber.Street))
                {
                    gps.Address = string.IsNullOrEmpty(addr.StreetNumber.Number)
                        ? addr.StreetNumber.Street
                        : $"{addr.StreetNumber.Street}{addr.StreetNumber.Number}号";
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
