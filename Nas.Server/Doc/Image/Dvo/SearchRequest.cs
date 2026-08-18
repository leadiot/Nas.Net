namespace Com.Scm.Nas.Doc.Image.Dvo
{
    public class SearchRequest : ScmSearchPageRequest
    {
        public const string SEARCH_CAT_CREATE_DATE = "cd";
        public const string SEARCH_CAT_CHANGE_DATE = "md";
        public const string SEARCH_CAT_SHOOT_DATE = "sd";
        public const string SEARCH_CAT_TAG = "tag";
        public const string SEARCH_CAT_ALL = "all";

        /// <summary>
        /// 过滤分类，支持shoot_date、create_date、change_date、tag
        /// </summary>
        public string cat { get; set; }

        public long cat_id { get; set; }

        /// <summary>
        /// 起始文件大小，单位字节
        /// </summary>
        public int from_size { get; set; }

        /// <summary>
        /// 结束文件大小，单位字节
        /// </summary>
        public int to_size { get; set; }

        /// <summary>
        /// 起始日期，格式：yyyy-MM-dd
        /// </summary>
        public string start_date { get; set; }

        /// <summary>
        /// 结束日期，格式：yyyy-MM-dd
        /// </summary>
        public string end_date { get; set; }

        public string tag { get; set; }

        /// <summary>
        /// 颜色列表，支持多选
        /// </summary>
        public List<string> colors { get; set; }

        /// <summary>
        /// 格式列表，支持多选
        /// </summary>
        public List<string> formats { get; set; }

        public string prop { get; set; }

        public string order { get; set; } = "desc";

        /// <summary>
        /// 宽高比列表，支持多选
        /// </summary>
        public List<string> ratios { get; set; }
    }
}
