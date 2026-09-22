using Com.Scm.Dvo;

namespace Com.Scm.Nas.App.MusicDetail.Dvo
{
    public class NasAppMusicDetailDvo : ScmDataDvo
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
        public string namec { get; set; }
    }
}
