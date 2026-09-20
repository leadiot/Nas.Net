using Com.Scm.Dvo;

namespace Com.Scm.Nas.App.AudioHeader.Dvo
{
    public class NasAppAudioHeaderDvo : ScmDataDvo
    {
        /// <summary>
        /// 名称
        /// </summary>
        public string title { get; set; }

        /// <summary>
        /// 数量
        /// </summary>
        public int qty { get; set; }

        /// <summary>
        /// 封面
        /// </summary>
        public string cover { get; set; }
    }
}
