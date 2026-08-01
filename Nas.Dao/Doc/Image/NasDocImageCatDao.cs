using Com.Scm.Dao;
using SqlSugar;

namespace Com.Scm.Nas.Doc.Image
{
    [SugarTable("nas_doc_image_cat")]
    public class NasDocImageCatDao : ScmDataDao
    {
        /// <summary>
        /// 分类名称
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// 上级ID
        /// </summary>
        public long pid { get; set; }

        /// <summary>
        /// 显示排序
        /// </summary>
        public int od { get; set; }
    }
}
