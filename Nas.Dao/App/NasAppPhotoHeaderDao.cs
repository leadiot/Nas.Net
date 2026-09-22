using Com.Scm.Dao.User;
using SqlSugar;

namespace Com.Scm.Nas.App
{
    /// <summary>
    /// 相册头档
    /// </summary>
    [SugarTable("nas_app_photo_header")]
    public class NasAppPhotoHeaderDao : ScmUserDataDao
    {
        /// <summary>
        /// 名称
        /// </summary>
        [SugarColumn(Length = 128, IsNullable = false)]
        public string namec { get; set; }

        public int od { get; set; }

        /// <summary>
        /// 数量
        /// </summary>
        public int qty { get; set; }

        /// <summary>
        /// 封面
        /// </summary>
        [SugarColumn(Length = 64, IsNullable = true)]
        public string cover { get; set; }

        /// <summary>
        /// 相册封面生成方式
        /// </summary>
        public NasCoverGenEnum gen { get; set; }
    }
}
