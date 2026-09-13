using Com.Scm.Dto;
using Com.Scm.Enums;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Sync
{
    public class SyncAppNotesDto : ScmDataDto, INasSyncDataDto
    {
        public ScmClientTypeEnum client { get; set; }

        public ScmNotesTypeEnum types { get; set; }

        /// <summary>
        /// 标题
        /// </summary>
        [Required]
        [StringLength(256)]
        public string title { get; set; }

        /// <summary>
        /// 内容
        /// </summary>
        public string content { get; set; }

        /// <summary>
        /// 文件夹/分类
        /// </summary>
        [StringLength(64)]
        public string folder { get; set; }

        /// <summary>
        /// 来源应用（如 MIUI Notes、Huawei Notes）
        /// </summary>
        [StringLength(16)]
        public string source { get; set; }

        /// <summary>
        /// 颜色
        /// </summary>
        public int color { get; set; }

        /// <summary>
        /// 便签创建时间
        /// </summary>
        public long date_created { get; set; }

        /// <summary>
        /// 便签修改时间
        /// </summary>
        public long date_modified { get; set; }

        /// <summary>
        /// 提醒时间
        /// </summary>
        public long reminder_time { get; set; }

        /// <summary>
        /// 是否置顶
        /// </summary>
        public bool pinned { get; set; }

        /// <summary>
        /// 是否已归档
        /// </summary>
        public bool archived { get; set; }

        /// <summary>
        /// 优先级 (0=普通, 1=重要, 2=紧急)
        /// </summary>
        public int priority { get; set; }

        /// <summary>
        /// 应用生成的ID
        /// </summary>
        [StringLength(64)]
        public string res_id { get; set; }

        /// <summary>
        /// 其它附加参数
        /// </summary>
        public Dictionary<string, string> os_params { get; set; }

        /// <summary>
        /// NAS系统ID
        /// </summary>
        public long nas_id { get; set; }

        /// <summary>
        /// 修改时间
        /// </summary>
        public long modify_time { get; set; }

        /// <summary>
        /// 数据删除标记
        /// </summary>
        public ScmRowDeleteEnum row_delete { get; set; }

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
