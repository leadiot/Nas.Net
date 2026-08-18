using Com.Scm.Dvo;

namespace Com.Scm.Nas.Doc.Image.Dvo
{
    public class NasDocImageCatDvo : ScmDvo
    {
        /// <summary>
        /// 分类图标
        /// </summary>
        public string icon { get; set; }

        /// <summary>
        /// 分类编码
        /// </summary>
        public string code { get; set; }

        /// <summary>
        /// 分类名称
        /// </summary>
        public string name { get; set; }

        public int qty { get; set; }

        public List<NasDocImageCatDvo> children { get; set; }
    }
}
