namespace Com.Scm.Nas.Geo
{
    /// <summary>
    /// 逆地理编码服务：组合本地城市判定与远程 IGeocoder 解析，提供完整的经纬度 → 地址转换。
    /// </summary>
    /// <remarks>
    /// 远程解析失败或未配置 IGeocoder 时，仍可基于本地内置的城市坐标范围给出粗略位置。
    /// </remarks>
    public class GeocoderService
    {
        private readonly IGeocoder _geocoder;

        /// <summary>
        /// 创建 GeocoderService
        /// </summary>
        /// <param name="geocoder">逆地理编码器（为 null 时仅使用本地判定）</param>
        public GeocoderService(IGeocoder geocoder = null)
        {
            _geocoder = geocoder;
        }

        /// <summary>
        /// 根据GPS坐标获取具体位置信息。
        /// 先做本地城市判定，再调用远程 IGeocoder 补充/覆盖详细字段。
        /// </summary>
        /// <param name="latitude">纬度（十进制度数）</param>
        /// <param name="longitude">经度（十进制度数）</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>包含位置信息的 GPS 数据对象</returns>
        public async Task<GpsData> GetLocationFromGpsAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default)
        {
            var gps = new GpsData
            {
                Latitude = latitude,
                Longitude = longitude,
                LatitudeRef = latitude >= 0 ? "N" : "S",
                LongitudeRef = longitude >= 0 ? "E" : "W"
            };

            TryLocalLocationLookup(latitude, longitude, gps);

            if (_geocoder != null)
            {
                try
                {
                    var resolved = await _geocoder.ReverseGeocodeAsync(longitude, latitude, cancellationToken);

                    // 保留本地查询结果，仅补充远程解析缺失的字段
                    gps.Location = resolved.Location ?? gps.Location;
                    gps.Address = resolved.Address ?? gps.Address;
                    gps.City = resolved.City ?? gps.City;
                    gps.Province = resolved.Province ?? gps.Province;
                    gps.Country = resolved.Country ?? gps.Country;
                }
                catch
                {
                    // 远程解析失败时保留本地查询结果
                }
            }

            return gps;
        }

        /// <summary>
        /// 基于内置坐标范围的本地城市粗判，避免远程调用即可得到常见城市信息
        /// </summary>
        private static void TryLocalLocationLookup(double latitude, double longitude, GpsData gps)
        {
            if (latitude > 39 && latitude < 41 && longitude > 116 && longitude < 117)
            {
                gps.Country = "中国";
                gps.Province = "北京市";
                gps.City = "北京市";
                gps.Location = "北京天安门广场附近";
            }
            else if (latitude > 31 && latitude < 32 && longitude > 121 && longitude < 122)
            {
                gps.Country = "中国";
                gps.Province = "上海市";
                gps.City = "上海市";
                gps.Location = "上海外滩附近";
            }
            else if (latitude > 23 && latitude < 24 && longitude > 113 && longitude < 114)
            {
                gps.Country = "中国";
                gps.Province = "广东省";
                gps.City = "广州市";
                gps.Location = "广州塔附近";
            }
            else if (latitude > 30 && latitude < 31 && longitude > 120 && longitude < 121)
            {
                gps.Country = "中国";
                gps.Province = "浙江省";
                gps.City = "杭州市";
                gps.Location = "杭州西湖附近";
            }
            else if (latitude > 29 && latitude < 30 && longitude > 106 && longitude < 107)
            {
                gps.Country = "中国";
                gps.Province = "重庆市";
                gps.City = "重庆市";
                gps.Location = "重庆解放碑附近";
            }
        }
    }
}
