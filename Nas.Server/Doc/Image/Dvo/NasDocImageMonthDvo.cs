namespace Com.Scm.Nas.Doc.Image.Dvo
{
    /// <summary>
    /// 拍摄月度统计项
    /// </summary>
    public class NasDocImageMonthDvo
    {
        /// <summary>
        /// 拍摄月份，格式为yyyy-MM
        /// </summary>
        public string month { get; set; }

        /// <summary>
        /// 当月照片数量
        /// </summary>
        public int qty { get; set; }
    }

    /// <summary>
    /// 拍摄月度统计结果
    /// </summary>
    public class NasDocImageMonthResultDvo
    {
        /// <summary>
        /// 照片总数量
        /// </summary>
        public int total { get; set; }

        /// <summary>
        /// 月度分组列表（按月份倒序）
        /// </summary>
        public List<NasDocImageMonthDvo> months { get; set; }
    }
}
