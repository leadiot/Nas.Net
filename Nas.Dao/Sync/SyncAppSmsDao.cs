using Com.Scm.Dao;
using Com.Scm.Enums;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Sync
{
    /// <summary>
    /// 短信
    /// </summary>
    [ScmTable(IsIgnore = true)]
    [SugarTable("nas_app_sms")]
    public class SyncAppSmsDao : ScmDataDao, IDeleteDao, INasSyncDao
    {
        public long user_id { get; set; }

        /// <summary>
        /// 来源应用中的资源 ID（如系统短信 _ID），配合来源应用去重
        /// </summary>
        [Required]
        [StringLength(64)]
        [SugarColumn(Length = 64)]
        public string res_id { get; set; }

        /// <summary>
        /// 对方号码
        /// </summary>
        [SugarColumn(Length = 64)]
        public string address { get; set; }

        /// <summary>
        /// 短信正文
        /// </summary>
        [Required]
        [StringLength(256)]
        [SugarColumn(Length = 256)]
        public string body { get; set; }

        /// <summary>
        /// 接收/发送时间戳（毫秒）
        /// </summary>
        public long date { get; set; }

        /// <summary>
        /// 短信类型：1 收件箱 2 已发送 3 草稿 4 发件箱 5 发送失败 6 待发送
        /// </summary>
        public int type { get; set; }

        /// <summary>
        /// 联系人 ID（原始系统通讯录 raw contact id）
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = true)]
        public string person { get; set; }

        /// <summary>
        /// 会话 ID
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = true)]
        public string thread_id { get; set; }

        /// <summary>
        /// 协议：0 SMS 1 MMS
        /// </summary>
        public int protocol { get; set; }

        /// <summary>
        /// 是否已读：0 未读 1 已读
        /// </summary>
        public int read { get; set; }

        /// <summary>
        /// 状态：-1 接收 0 完整 2 待发送 3 队列 5 发送中 6 待发送
        /// </summary>
        public int status { get; set; }

        /// <summary>
        /// 用户是否已查看：0 未查看 1 已查看
        /// </summary>
        public int seen { get; set; }

        /// <summary>
        /// 主题
        /// </summary>
        [StringLength(512)]
        [SugarColumn(Length = 512, IsNullable = true)]
        public string subject { get; set; }

        /// <summary>
        /// 短信服务中心
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = true)]
        public string service_center { get; set; }

        /// <summary>
        /// 是否锁定：0 否 1 是
        /// </summary>
        public int locked { get; set; }

        /// <summary>
        /// 错误码
        /// </summary>
        public int error_code { get; set; }

        /// <summary>
        /// 发送时间戳
        /// </summary>
        public long date_sent { get; set; }

        /// <summary>
        /// 创建者
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = true)]
        public string creator { get; set; }

        /// <summary>
        /// 优先级
        /// </summary>
        public int priority { get; set; }

        /// <summary>
        /// 回复路径
        /// </summary>
        [StringLength(16)]
        [SugarColumn(Length = 16, IsNullable = true)]
        public string reply_path_present { get; set; }

        /// <summary>
        /// 送达日期
        /// </summary>
        public long delivery_date { get; set; }

        /// <summary>
        /// 锁定状态
        /// </summary>
        public int locked_as { get; set; }

        /// <summary>
        /// 来源应用
        /// </summary>
        public int source { get; set; }

        /// <summary>
        /// 其它附加参数
        /// </summary>
        [SugarColumn(Length = 1024, IsNullable = true, IsJson = true)]
        public Dictionary<string, string> os_params { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public ScmRowDeleteEnum row_delete { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public long modify_time { get; set; }
    }
}
