namespace Com.Scm.Nas.Config
{
    /// <summary>
    /// 逆地理编码配置
    /// </summary>
    public class GeocoderConfig
    {
        public const string NAME = "Geocoder";

        /// <summary>
        /// 服务提供商：None（不启用）/ Osm / Amap / Baidu / Tencent
        /// </summary>
        public string Provider { get; set; } = "None";

        /// <summary>
        /// 高德 Web 服务 API 密钥（Provider=Amap 时必填）
        /// </summary>
        public string AmapKey { get; set; }

        /// <summary>
        /// 百度地图开放平台 AK（Provider=Baidu 时必填）
        /// </summary>
        public string BaiduAk { get; set; }

        /// <summary>
        /// 腾讯位置服务 WebService API Key（Provider=Tencent 时必填）
        /// </summary>
        public string TencentKey { get; set; }

        /// <summary>
        /// 请求超时时间（秒）
        /// </summary>
        public int TimeoutSeconds { get; set; } = 5;
    }
}
