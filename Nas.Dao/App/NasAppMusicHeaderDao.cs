using Com.Scm.Dao.User;
using SqlSugar;

namespace Com.Scm.Nas.App
{
    /// <summary>
    /// 音乐主档
    /// </summary>
    [SugarTable("nas_app_music_header")]
    public class NasAppMusicHeaderDao : ScmUserDataDao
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
    }
}
