using Com.Scm.Dto;
using Com.Scm.Enums;

namespace Com.Scm.Nas
{
    public class NasSyncDataDto : ScmDataDto, INasSyncDto
    {
        /// <summary>
        /// NAS系统ID
        /// </summary>
        public long nas_id { get; set; }

        /// <summary>
        /// 数据删除标记
        /// </summary>
        public ScmRowDeleteEnum row_delete { get; set; }

        /// <summary>
        /// 修改时间（多端同步使用）
        /// </summary>
        public long modify_time { get; set; }

        /// <summary>
        /// 上次同步时间
        /// </summary>
        public long last_sync_time { get; set; }

        /// <summary>
        /// 同步结果
        /// </summary>
        public NasSyncResultEnum sync_result { get; set; }
    }
}
