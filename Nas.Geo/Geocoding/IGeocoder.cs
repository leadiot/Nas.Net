namespace Com.Scm.Nas.Geo
{
    /// <summary>
    /// 逆地理编码接口，将经纬度转换为结构化地址信息
    /// </summary>
    public interface IGeocoder
    {
        /// <summary>
        /// 逆地理编码：经纬度 → 结构化地址
        /// </summary>
        /// <param name="longitude">经度</param>
        /// <param name="latitude">纬度</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>填充了地址信息的 GpsData</returns>
        Task<GpsData> ReverseGeocodeAsync(double longitude, double latitude, CancellationToken cancellationToken = default);
    }
}
