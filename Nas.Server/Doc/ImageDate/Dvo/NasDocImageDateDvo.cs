using Com.Scm.Dvo;

namespace Com.Scm.Nas.Doc.ImageDate.Dvo
{
    public class NasDocImageDateDvo : ScmDvo
    {
        /// <summary>
        /// 拍摄日期，格式为yyyy-MM-dd
        /// </summary>
        public string date { get; set; }

        /// <summary>
        /// 引用数量
        /// </summary>
        public int qty { get; set; }
    }
}
