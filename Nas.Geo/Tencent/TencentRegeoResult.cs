using System.Text.Json.Serialization;

namespace Com.Scm.Nas.Geo.Tencent
{
    /// <summary>
    /// 腾讯地图逆地理编码响应结果
    /// 文档: https://lbs.qq.com/service/webService/webServiceGuide/address/Gcoder
    /// </summary>
    public class TencentRegeoResult
    {
        /// <summary>
        /// 状态码（0=正常，其他为异常）
        /// </summary>
        [JsonPropertyName("status")]
        public int Status { get; set; }

        /// <summary>
        /// 状态说明
        /// </summary>
        [JsonPropertyName("message")]
        public string Message { get; set; }

        /// <summary>
        /// 本次请求的唯一标识
        /// </summary>
        [JsonPropertyName("request_id")]
        public string RequestId { get; set; }

        /// <summary>
        /// 逆地址解析结果
        /// </summary>
        [JsonPropertyName("result")]
        public TencentRegeo Result { get; set; }
    }

    /// <summary>
    /// 腾讯逆地理编码数据
    /// </summary>
    public class TencentRegeo
    {
        /// <summary>
        /// 以行政区划+道路+门牌号等信息组成的标准格式化地址
        /// </summary>
        [JsonPropertyName("address")]
        public string Address { get; set; }

        /// <summary>
        /// 结合知名地点形成的描述性地址，更具人性化特点
        /// </summary>
        [JsonPropertyName("formatted_addresses")]
        public TencentFormattedAddresses FormattedAddresses { get; set; }

        /// <summary>
        /// 地址部件，address不满足需求时可自行拼接
        /// </summary>
        [JsonPropertyName("address_component")]
        public TencentAddressComponent AddressComponent { get; set; }

        /// <summary>
        /// 行政区划信息
        /// </summary>
        [JsonPropertyName("ad_info")]
        public TencentAdInfo AdInfo { get; set; }

        /// <summary>
        /// 坐标相对位置参考（famous_area/business_area/town/landmark_l1/landmark_l2/street/street_number/crossroad/water/ocean）
        /// </summary>
        [JsonPropertyName("address_reference")]
        public TencentAddressReference AddressReference { get; set; }

        /// <summary>
        /// 查询的周边poi的总数（仅 get_poi=1 时返回）
        /// </summary>
        [JsonPropertyName("poi_count")]
        public int PoiCount { get; set; }

        /// <summary>
        /// 周边地点（POI/AOI）列表（仅 get_poi=1 时返回）
        /// </summary>
        [JsonPropertyName("pois")]
        public List<TencentPoi> Pois { get; set; }
    }

    /// <summary>
    /// 描述性地址
    /// </summary>
    public class TencentFormattedAddresses
    {
        /// <summary>
        /// 推荐使用的地址描述，描述精确性较高
        /// </summary>
        [JsonPropertyName("recommend")]
        public string Recommend { get; set; }

        /// <summary>
        /// 粗略位置描述
        /// </summary>
        [JsonPropertyName("rough")]
        public string Rough { get; set; }

        /// <summary>
        /// 基于附近关键地点（POI）的精确地址
        /// </summary>
        [JsonPropertyName("standard_address")]
        public string StandardAddress { get; set; }
    }

    /// <summary>
    /// 地址部件
    /// </summary>
    public class TencentAddressComponent
    {
        /// <summary>
        /// 国家
        /// </summary>
        [JsonPropertyName("nation")]
        public string Nation { get; set; }

        /// <summary>
        /// 省
        /// </summary>
        [JsonPropertyName("province")]
        public string Province { get; set; }

        /// <summary>
        /// 市（省直辖县级区划时 city 与 district 均返回此城市）
        /// </summary>
        [JsonPropertyName("city")]
        public string City { get; set; }

        /// <summary>
        /// 区，可能为空字串
        /// </summary>
        [JsonPropertyName("district")]
        public string District { get; set; }

        /// <summary>
        /// 道路，可能为空字串
        /// </summary>
        [JsonPropertyName("street")]
        public string Street { get; set; }

        /// <summary>
        /// 门牌，可能为空字串
        /// </summary>
        [JsonPropertyName("street_number")]
        public string StreetNumber { get; set; }
    }

    /// <summary>
    /// 行政区划信息
    /// </summary>
    public class TencentAdInfo
    {
        /// <summary>
        /// 国家代码（ISO3166标准3位数字码）
        /// </summary>
        [JsonPropertyName("nation_code")]
        public string NationCode { get; set; }

        /// <summary>
        /// 行政区划代码
        /// </summary>
        [JsonPropertyName("adcode")]
        public string Adcode { get; set; }

        /// <summary>
        /// 城市代码（国家码+行政区划代码组合，9位）
        /// </summary>
        [JsonPropertyName("city_code")]
        public string CityCode { get; set; }

        /// <summary>
        /// 城市电话区号
        /// </summary>
        [JsonPropertyName("phone_area_code")]
        public string PhoneAreaCode { get; set; }

        /// <summary>
        /// 行政区划名称
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; }

        /// <summary>
        /// 行政区划中心点坐标
        /// </summary>
        [JsonPropertyName("location")]
        public TencentLocation Location { get; set; }

        /// <summary>
        /// 国家
        /// </summary>
        [JsonPropertyName("nation")]
        public string Nation { get; set; }

        /// <summary>
        /// 省 / 直辖市
        /// </summary>
        [JsonPropertyName("province")]
        public string Province { get; set; }

        /// <summary>
        /// 市 / 地级区 及同级行政区划
        /// </summary>
        [JsonPropertyName("city")]
        public string City { get; set; }

        /// <summary>
        /// 区 / 县级市 及同级行政区划
        /// </summary>
        [JsonPropertyName("district")]
        public string District { get; set; }
    }

    /// <summary>
    /// 坐标相对位置参考
    /// </summary>
    public class TencentAddressReference
    {
        /// <summary>
        /// 知名区域（商圈或高知名度区域）
        /// </summary>
        [JsonPropertyName("famous_area")]
        public TencentReferenceItem FamousArea { get; set; }

        /// <summary>
        /// 商圈（目前与 famous_area 一致）
        /// </summary>
        [JsonPropertyName("business_area")]
        public TencentReferenceItem BusinessArea { get; set; }

        /// <summary>
        /// 乡镇/街道（四级行政区划）
        /// </summary>
        [JsonPropertyName("town")]
        public TencentReferenceItem Town { get; set; }

        /// <summary>
        /// 一级地标（可识别性强、规模较大）
        /// </summary>
        [JsonPropertyName("landmark_l1")]
        public TencentReferenceItem LandmarkL1 { get; set; }

        /// <summary>
        /// 二级地标（更精确、规模更小）
        /// </summary>
        [JsonPropertyName("landmark_l2")]
        public TencentReferenceItem LandmarkL2 { get; set; }

        /// <summary>
        /// 道路
        /// </summary>
        [JsonPropertyName("street")]
        public TencentReferenceItem Street { get; set; }

        /// <summary>
        /// 门牌
        /// </summary>
        [JsonPropertyName("street_number")]
        public TencentReferenceItem StreetNumber { get; set; }

        /// <summary>
        /// 交叉路口
        /// </summary>
        [JsonPropertyName("crossroad")]
        public TencentReferenceItem Crossroad { get; set; }

        /// <summary>
        /// 水系
        /// </summary>
        [JsonPropertyName("water")]
        public TencentReferenceItem Water { get; set; }
    }

    /// <summary>
    /// 参考位置项（famous_area/business_area/town/landmark_l1/landmark_l2/street/street_number/crossroad/water 通用结构）
    /// </summary>
    public class TencentReferenceItem
    {
        /// <summary>
        /// 地点唯一标识
        /// </summary>
        [JsonPropertyName("id")]
        public string Id { get; set; }

        /// <summary>
        /// 名称/标题
        /// </summary>
        [JsonPropertyName("title")]
        public string Title { get; set; }

        /// <summary>
        /// 坐标
        /// </summary>
        [JsonPropertyName("location")]
        public TencentLocation Location { get; set; }

        /// <summary>
        /// 此参考位置到输入坐标的直线距离
        /// </summary>
        [JsonPropertyName("_distance")]
        public double Distance { get; set; }

        /// <summary>
        /// 此参考位置到输入坐标的方位关系（北、南、内等）
        /// </summary>
        [JsonPropertyName("_dir_desc")]
        public string DirDesc { get; set; }
    }

    /// <summary>
    /// 腾讯坐标点
    /// </summary>
    public class TencentLocation
    {
        [JsonPropertyName("lat")]
        public double Lat { get; set; }

        [JsonPropertyName("lng")]
        public double Lng { get; set; }
    }

    /// <summary>
    /// 腾讯 POI 信息
    /// </summary>
    public class TencentPoi
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("address")]
        public string Address { get; set; }

        [JsonPropertyName("category")]
        public string Category { get; set; }

        [JsonPropertyName("location")]
        public TencentLocation Location { get; set; }

        [JsonPropertyName("_distance")]
        public double Distance { get; set; }

        [JsonPropertyName("_dir_desc")]
        public string DirDesc { get; set; }
    }
}
