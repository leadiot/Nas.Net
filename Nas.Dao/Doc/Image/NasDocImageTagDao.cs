using Com.Scm.Dao;
using SqlSugar;

namespace Com.Scm.Nas.Doc.Image
{
    /// <summary>
    /// 图标标签
    /// </summary>
    [SugarTable("nas_doc_image_color")]
    public class NasDocImageTagDao : ScmDataDao
    {
        public long image_id { get; set; }

        public string namec { get; set; }

        public int qty { get; set; }
    }
}
