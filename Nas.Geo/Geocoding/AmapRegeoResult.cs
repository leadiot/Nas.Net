using System.Text.Json;
using System.Text.Json.Serialization;

namespace Com.Scm.Nas.Geo
{
    /// <summary>
    /// 高德地图逆地理编码响应结果
    /// </summary>
    public class AmapRegeoResult
    {
        /// <summary>
        /// 返回结果状态值（1=成功，0=失败）
        /// </summary>
        [JsonPropertyName("status")]
        public string Status { get; set; }

        /// <summary>
        /// 返回状态说明
        /// </summary>
        [JsonPropertyName("info")]
        public string Info { get; set; }

        /// <summary>
        /// 返回结果数目
        /// </summary>
        [JsonPropertyName("count")]
        public string Count { get; set; }

        /// <summary>
        /// 逆地理编码结果
        /// </summary>
        [JsonPropertyName("regeocode")]
        public AmapRegeo Regeocode { get; set; }
    }

    /// <summary>
    /// 逆地理编码数据
    /// </summary>
    public class AmapRegeo
    {
        /// <summary>
        /// 结构化地址信息
        /// </summary>
        [JsonPropertyName("formatted_address")]
        public string FormattedAddress { get; set; }

        /// <summary>
        /// 地址元素
        /// </summary>
        [JsonPropertyName("addressComponent")]
        public AmapAddressComponent AddressComponent { get; set; }

        /// <summary>
        /// 道路信息列表（extensions=all 时返回）
        /// </summary>
        [JsonPropertyName("roads")]
        public List<AmapRoad> Roads { get; set; }

        /// <summary>
        /// POI 信息列表（extensions=all 时返回）
        /// </summary>
        [JsonPropertyName("pois")]
        public List<AmapPoi> Pois { get; set; }
    }

    /// <summary>
    /// 地址元素列表
    /// </summary>
    public class AmapAddressComponent
    {
        /// <summary>
        /// 国家
        /// </summary>
        [JsonPropertyName("country")]
        public string Country { get; set; }

        /// <summary>
        /// 省份
        /// </summary>
        [JsonPropertyName("province")]
        public string Province { get; set; }

        /// <summary>
        /// 城市（直辖市可能为空数组）
        /// </summary>
        [JsonPropertyName("city")]
        public object City { get; set; }

        /// <summary>
        /// 城市编码
        /// </summary>
        [JsonPropertyName("citycode")]
        public string CityCode { get; set; }

        /// <summary>
        /// 区县
        /// </summary>
        [JsonPropertyName("district")]
        public string District { get; set; }

        /// <summary>
        /// 行政区编码
        /// </summary>
        [JsonPropertyName("adcode")]
        public string Adcode { get; set; }

        /// <summary>
        /// 乡镇/街道
        /// </summary>
        [JsonPropertyName("township")]
        public string Township { get; set; }

        /// <summary>
        /// 乡镇街道编码
        /// </summary>
        [JsonPropertyName("towncode")]
        public string TownCode { get; set; }

        /// <summary>
        /// 门牌信息
        /// </summary>
        [JsonPropertyName("streetNumber")]
        public AmapStreetNumber StreetNumber { get; set; }

        /// <summary>
        /// 所属海域信息
        /// </summary>
        [JsonPropertyName("seaArea")]
        public string SeaArea { get; set; }

        /// <summary>
        /// 商圈列表
        /// </summary>
        [JsonPropertyName("businessAreas")]
        public List<AmapBusinessArea> BusinessAreas { get; set; }

        /// <summary>
        /// 获取城市名称（高德API中直辖市该字段返回空数组）
        /// </summary>
        [JsonIgnore]
        public string CityName
        {
            get
            {
                if (City is string s && !string.IsNullOrEmpty(s)) return s;
                if (City is JsonElement e && e.ValueKind == JsonValueKind.String) return e.GetString();
                return Province;
            }
        }
    }

    /// <summary>
    /// 门牌信息
    /// </summary>
    public class AmapStreetNumber
    {
        [JsonPropertyName("street")]
        public string Street { get; set; }

        [JsonPropertyName("number")]
        public string Number { get; set; }

        [JsonPropertyName("location")]
        public string Location { get; set; }

        [JsonPropertyName("direction")]
        public string Direction { get; set; }

        [JsonPropertyName("distance")]
        public string Distance { get; set; }
    }

    /// <summary>
    /// 商圈信息
    /// </summary>
    public class AmapBusinessArea
    {
        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("location")]
        public string Location { get; set; }
    }

    /// <summary>
    /// 道路信息
    /// </summary>
    public class AmapRoad
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("distance")]
        public string Distance { get; set; }

        [JsonPropertyName("direction")]
        public string Direction { get; set; }

        [JsonPropertyName("location")]
        public string Location { get; set; }
    }

    /// <summary>
    /// POI 信息
    /// </summary>
    public class AmapPoi
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("tel")]
        public string Tel { get; set; }

        [JsonPropertyName("distance")]
        public string Distance { get; set; }

        [JsonPropertyName("direction")]
        public string Direction { get; set; }

        [JsonPropertyName("address")]
        public string Address { get; set; }

        [JsonPropertyName("location")]
        public string Location { get; set; }

        [JsonPropertyName("businessarea")]
        public string BusinessArea { get; set; }
    }
}
