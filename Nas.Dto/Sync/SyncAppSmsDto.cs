using Com.Scm.Dto;
using Com.Scm.Enums;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Sync
{
    public class SyncAppSmsDto : ScmDataDto, NasSyncDataDto
    {
        /// <summary>
        /// NAS系统ID
        /// </summary>
        public long nas_id { get; set; }

        /// <summary>
        /// 短信类型
        /// </summary>
        public ScmSmsTypeEnum type { get; set; }

        /// <summary>
        /// 短信协议
        /// </summary>
        public ScmSmsProtocolEnum protocol { get; set; }

        /// <summary>
        /// 电话号码
        /// </summary>
        [Required]
        [StringLength(64)]
        public string address { get; set; }

        /// <summary>
        /// 联系人姓名
        /// </summary>
        [StringLength(32)]
        public string name { get; set; }

        /// <summary>
        /// 短信内容
        /// </summary>
        [Required]
        public string body { get; set; }

        /// <summary>
        /// 外部文件数量
        /// </summary>
        public int files { get; set; }

        /// <summary>
        /// 主题
        /// </summary>
        [StringLength(128)]
        public string subject { get; set; }

        /// <summary>
        /// 颜色
        /// </summary>
        public int color { get; set; }

        /// <summary>
        /// 接收/发送时间戳（毫秒）
        /// </summary>
        public long date { get; set; }

        /// <summary>
        /// 送达日期
        /// </summary>
        public long delivery_date { get; set; }

        /// <summary>
        /// 是否已读：0 未读 1 已读
        /// </summary>
        public ScmSmsReadEnum read { get; set; }

        /// <summary>
        /// 联系人ID
        /// </summary>
        public long contacts_id { get; set; }

        /// <summary>
        /// 来源应用
        /// </summary>
        [StringLength(16)]
        public string source { get; set; }

        /// <summary>
        /// 来源终端
        /// </summary>
        public long terminal_id { get; set; }

        /// <summary>
        /// 来源应用ID
        /// </summary>
        [StringLength(64)]
        public string res_id { get; set; }

        /// <summary>
        /// 其它附加参数
        /// </summary>
        public Dictionary<string, string> os_params { get; set; }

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
