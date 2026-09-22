using Com.Scm.Dao;
using SqlSugar;

namespace Com.Scm.Nas.App
{
    /// <summary>
    /// 相册明细
    /// </summary>
    [SugarTable("nas_app_photo_detail")]
    public class NasAppPhotoDetailDao : ScmDataDao
    {
        /// <summary>
        /// 收藏ID
        /// </summary>
        public long header_id { get; set; }

        /// <summary>
        /// 资源ID
        /// </summary>
        public long res_id { get; set; }

        /// <summary>
        /// 资源名称
        /// </summary>
        [SugarColumn(Length = 256, IsNullable = false)]
        public string namec { get; set; }
    }
}
