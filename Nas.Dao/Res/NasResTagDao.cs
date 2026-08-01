using Com.Scm.Dao;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Res
{
    /// <summary>
    /// 资源标签
    /// </summary>
    [SugarTable("nas_res_tag")]
    public class NasResTagDao : ScmDataDao
    {
        /// <summary>
        /// 标签名称
        /// </summary>
        [StringLength(32)]
        [SugarColumn(Length = 32, IsNullable = false)]
        public string namec { get; set; }

        /// <summary>
        /// 引用数量
        /// </summary>
        public int qty { get; set; }
    }
}
