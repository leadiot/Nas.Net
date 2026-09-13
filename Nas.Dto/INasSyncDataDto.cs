using Com.Scm.Enums;

namespace Com.Scm.Nas
{
    public interface INasSyncDataDto
    {
        /// <summary>
        /// 服务端ID（仅服务端维护，客户端不做任何赋值处理）
        /// </summary>
        public long nas_id { get; set; }

        /// <summary>
        /// 数据删除标识
        /// </summary>
        public ScmRowDeleteEnum row_delete { get; set; }

        /// <summary>
        /// 上次同步时间（服务端）
        /// 此属性仅由客户端维护，服务端仅做比对，不做任何赋值处理
        /// </summary>
        public long last_sync_time { get; set; }

        /// <summary>
        /// 更新时间
        /// 每次更新以后，需要返回服务端的更新时间
        /// </summary>
        public long modify_time { get; set; }

        /// <summary>
        /// 同步结果
        /// </summary>
        public NasSyncResultEnum sync_result { get; set; }
    }
}
