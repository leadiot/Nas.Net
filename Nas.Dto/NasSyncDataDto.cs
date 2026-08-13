namespace Com.Scm.Nas
{
    public interface NasSyncDataDto
    {
        /// <summary>
        /// 上次同步时间（服务端）
        /// </summary>
        public long last_sync_time { get; set; }

        /// <summary>
        /// 本地更新时间（客户端）
        /// TODO:有待商议，是否同update_time
        /// </summary>
        public long modify_time { get; set; }
    }
}
