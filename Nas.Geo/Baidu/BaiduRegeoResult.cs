using System.Text.Json.Serialization;

namespace Com.Scm.Nas.Geo
{
    /// <summary>
    /// 百度地图逆地理编码响应结果
    /// 文档: https://lbs.baidu.com/docs/webapi?title=reverse_geocoding/guide/webservice-geocoding-abroad-base
    /// </summary>
    public class BaiduRegeoResult
    {
        /// <summary>
        /// 状态码（0=成功，其他值为失败）
        /// </summary>
        [JsonPropertyName("status")]
        public int Status { get; set; }

        /// <summary>
        /// 状态说明
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; }

        /// <summary>
        /// 逆地理编码结果
        /// </summary>
        [JsonPropertyName("result")]
        public BaiduRegeo Result { get; set; }
    }

    /// <summary>
    /// 百度逆地理编码数据
    /// </summary>
    public class BaiduRegeo
    {
        /// <summary>
        /// 坐标点（百度坐标系 bd09ll）
        /// </summary>
        [JsonPropertyName("location")]
        public BaiduLocation Location { get; set; }

        /// <summary>
        /// 结构化地址信息
        /// </summary>
        [JsonPropertyName("formatted_address")]
        public string FormattedAddress { get; set; }

        /// <summary>
        /// 商圈名称
        /// </summary>
        [JsonPropertyName("business")]
        public string Business { get; set; }

        /// <summary>
        /// 地址元素
        /// </summary>
        [JsonPropertyName("addressComponent")]
        public BaiduAddressComponent AddressComponent { get; set; }

        /// <summary>
        /// POI 信息列表（extensions_poi=1 时返回）
        /// </summary>
        [JsonPropertyName("pois")]
        public List<BaiduPoi> Pois { get; set; }
    }

    /// <summary>
    /// 百度坐标点
    /// </summary>
    public class BaiduLocation
    {
        [JsonPropertyName("lng")]
        public double Lng { get; set; }

        [JsonPropertyName("lat")]
        public double Lat { get; set; }
    }

    /// <summary>
    /// 百度地址元素
    /// </summary>
    public class BaiduAddressComponent
    {
        /// <summary>
        /// 国家
        /// </summary>
        [JsonPropertyName("country")]
        public string Country { get; set; }

        /// <summary>
        /// 国家代码
        /// </summary>
        [JsonPropertyName("country_code")]
        public int CountryCode { get; set; }

        /// <summary>
        /// 国家 ISO 代码（三位）
        /// </summary>
        [JsonPropertyName("country_code_iso")]
        public string CountryCodeIso { get; set; }

        /// <summary>
        /// 国家 ISO 代码（两位）
        /// </summary>
        [JsonPropertyName("country_code_iso2")]
        public string CountryCodeIso2 { get; set; }

        /// <summary>
        /// 省份
        /// </summary>
        [JsonPropertyName("province")]
        public string Province { get; set; }

        /// <summary>
        /// 城市（直辖市与省份同名）
        /// </summary>
        [JsonPropertyName("city")]
        public string City { get; set; }

        /// <summary>
        /// 城市级别（1=省会/直辖市，2=地级市，3=区县等）
        /// </summary>
        [JsonPropertyName("city_level")]
        public int CityLevel { get; set; }

        /// <summary>
        /// 区县
        /// </summary>
        [JsonPropertyName("district")]
        public string District { get; set; }

        /// <summary>
        /// 乡镇/街道
        /// </summary>
        [JsonPropertyName("town")]
        public string Town { get; set; }

        /// <summary>
        /// 乡镇编码
        /// </summary>
        [JsonPropertyName("town_code")]
        public string TownCode { get; set; }

        /// <summary>
        /// 行政区编码
        /// </summary>
        [JsonPropertyName("adcode")]
        public string Adcode { get; set; }

        /// <summary>
        /// 街道名称
        /// </summary>
        [JsonPropertyName("street")]
        public string Street { get; set; }

        /// <summary>
        /// 门牌号
        /// </summary>
        [JsonPropertyName("street_number")]
        public string StreetNumber { get; set; }

        /// <summary>
        /// 距离
        /// </summary>
        [JsonPropertyName("distance")]
        public string Distance { get; set; }

        /// <summary>
        /// 方向
        /// </summary>
        [JsonPropertyName("direction")]
        public string Direction { get; set; }
    }

    /// <summary>
    /// 百度 POI 信息
    /// </summary>
    public class BaiduPoi
    {
        [JsonPropertyName("addr")]
        public string Addr { get; set; }

        [JsonPropertyName("cp")]
        public string Cp { get; set; }

        [JsonPropertyName("direction")]
        public string Direction { get; set; }

        [JsonPropertyName("distance")]
        public string Distance { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("poiType")]
        public string PoiType { get; set; }

        [JsonPropertyName("tag")]
        public string Tag { get; set; }

        [JsonPropertyName("tel")]
        public string Tel { get; set; }

        [JsonPropertyName("uid")]
        public string Uid { get; set; }

        [JsonPropertyName("zip")]
        public string Zip { get; set; }
    }
}
