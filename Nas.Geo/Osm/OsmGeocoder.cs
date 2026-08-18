using System.Text.Json;

namespace Com.Scm.Nas.Geo
{
    /// <summary>
    /// OpenStreetMap (Nominatim) 逆地理编码实现
    /// 文档: https://nominatim.org/release-docs/develop/api/Reverse/
    /// </summary>
    public class OsmGeocoder : IGeocoder
    {
        private const string REGEO_URL = "https://nominatim.openstreetmap.org/reverse";

        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;

        /// <summary>
        /// 请求超时时间（秒）
        /// </summary>
        public int TimeoutSeconds { get; set; } = 5;

        /// <summary>
        /// 创建 OSM 逆地理编码客户端
        /// </summary>
        /// <param name="httpClient">可选，外部传入的HttpClient</param>
        public OsmGeocoder(HttpClient httpClient = null)
        {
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
        /// 逆地理编码：经纬度 → 结构化地址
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

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));

                var url = $"{REGEO_URL}?lat={latitude}&lon={longitude}&format=json&addressdetails=1&language=zh";

                var response = await _httpClient.GetAsync(url, cts.Token);
                if (!response.IsSuccessStatusCode)
                    return gps;

                var json = await response.Content.ReadAsStringAsync(cts.Token);
                var result = JsonSerializer.Deserialize<NominatimResult>(json);

                if (result != null)
                {
                    gps.Location = result.DisplayName;
                    gps.Address = result.Address?.Road;
                    gps.City = result.Address?.City ?? result.Address?.Town ?? result.Address?.Village;
                    gps.Province = result.Address?.State;
                    gps.Country = result.Address?.Country;
                }
            }
            catch { }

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
