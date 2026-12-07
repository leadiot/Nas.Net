namespace Com.Scm.Nas.Sync.Folder.Rnr
{
    public class GetLogRequest : ScmSearchPageRequest
    {
        /// <summary>
        /// 目录ID（单个）
        /// </summary>
        public long folder_id { get; set; }

        /// <summary>
        /// 目录ID（多个）
        /// </summary>
        public List<long> ids { get; set; }

        /// <summary>
        /// 长轮询等待秒数，0 表示立即返回
        /// </summary>
        public int wait { get; set; }
    }
}
