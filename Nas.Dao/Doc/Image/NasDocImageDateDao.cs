using Com.Scm.Dao;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Doc.Image
{
    [SugarTable("nas_doc_image_date")]
    public class NasDocImageDateDao : ScmDataDao
    {
        /// <summary>
        /// 日期类型
        /// </summary>
        public NasImageDateEnum type { get; set; }

        /// <summary>
        /// 拍摄日期，格式为yyyy-MM-dd
        /// </summary>
        [StringLength(10)]
        [SugarColumn(Length = 10, IsNullable = false)]
        public string date { get; set; }

        /// <summary>
        /// 引用数量
        /// </summary>
        public int qty { get; set; }
    }
}
