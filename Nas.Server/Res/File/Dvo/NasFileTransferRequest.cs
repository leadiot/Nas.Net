using Com.Scm.Request;

namespace Com.Scm.Nas.Res.File.Dvo
{
    public class NasFileTransferRequest : ScmRequest
    {
        /// <summary>
        /// 源文件或目录路径
        /// </summary>
        public List<long> files { get; set; }

        /// <summary>
        /// 目标目录路径
        /// </summary>
        public long path { get; set; }

        /// <summary>
        /// 是否覆盖已存在的目标
        /// </summary>
        public bool overwrite { get; set; }
    }
}
