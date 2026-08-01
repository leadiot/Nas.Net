using System.Text.Json;
using System.Web;

namespace Com.Scm.Nas.Geo.Tencent
{
    /// <summary>
    /// 腾讯地图逆地理编码客户端，通过经纬度查询结构化地址信息。
    /// API文档: https://lbs.qq.com/service/webService/webServiceGuide/address/Gcoder
    /// </summary>
    /// <remarks>
    /// 注意：腾讯地图 API 仅支持 GCJ02 坐标系（火星坐标系），无 coordtype 转换参数。
    /// EXIF 中的 GPS 原始坐标为 WGS84，直接传入会存在数十米至百米量级偏移，
    /// 如需精确解析，调用方应先完成 WGS84→GCJ02 坐标转换。
    /// （本实现与 AmapGeocoder 保持一致：直接透传坐标。）
    /// </remarks>
    public class TencentGeocoder : IGeocoder
    {
        private const string REGEO_URL = "https://apis.map.qq.com/ws/geocoder/v1/";

        private readonly string _key;
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;

        /// <summary>
        /// 请求超时时间（秒）
        /// </summary>
        public int TimeoutSeconds { get; set; } = 5;

        /// <summary>
        /// 是否返回周边 POI 列表
        /// </summary>
        public bool GetPoi { get; set; } = false;

        /// <summary>
        /// POI 控制参数（如 address_format=short;policy=1;radius=1000;orderby=_distance）
        /// 仅在 GetPoi=true 时生效
        /// </summary>
        public string PoiOptions { get; set; }

        /// <summary>
        /// 创建腾讯逆地理编码客户端
        /// </summary>
        /// <param name="key">腾讯位置服务 WebService API Key</param>
        /// <param name="httpClient">可选，外部传入的HttpClient（不传入则内部创建）</param>
        public TencentGeocoder(string key, HttpClient httpClient = null)
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentException("腾讯地图Key不能为空", nameof(key));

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
        /// 逆地理编码（腾讯专有）：返回完整结果对象，包含 POI 等扩展信息
        /// </summary>
        public async Task<TencentRegeoResult> ReverseGeocodeDetailAsync(
            double longitude,
            double latitude,
            bool getPoi = false,
            CancellationToken cancellationToken = default)
        {
            // 腾讯 location 参数：纬度在前，经度在后
            var location = $"{latitude:F6},{longitude:F6}";

            var query = HttpUtility.ParseQueryString(string.Empty);
            query["key"] = _key;
            query["location"] = location;
            query["output"] = "json";

            if (getPoi || GetPoi)
            {
                query["get_poi"] = "1";
                if (!string.IsNullOrEmpty(PoiOptions))
                    query["poi_options"] = PoiOptions;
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
                var result = JsonSerializer.Deserialize<TencentRegeoResult>(json);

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

            var r = result.Result;

            // 优先使用描述性地址 recommend，其次标准 address
            gps.Location = r.FormattedAddresses?.Recommend ?? r.Address;

            var addr = r.AddressComponent;
            if (addr != null)
            {
                gps.Country = addr.Nation;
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
                else
                {
                    // 街道缺失时回退到标准格式化地址
                    gps.Address = r.Address;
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
