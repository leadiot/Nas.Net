using Com.Scm.Dao;
using Com.Scm.Dao.User;
using Com.Scm.Enums;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.App
{
    /// <summary>
    /// 便签
    /// </summary>
    [SugarTable("nas_app_notes")]
    public class NasAppNotesDao : ScmUserDataDao, IDeleteDao
    {
        /// <summary>
        /// 应用生成的ID
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = true)]
        public string res_id { get; set; }

        /// <summary>
        /// 标题
        /// </summary>
        [StringLength(256)]
        [SugarColumn(Length = 256, IsNullable = false)]
        public string title { get; set; }

        /// <summary>
        /// 内容
        /// </summary>
        public string content { get; set; }

        /// <summary>
        /// 文件夹/分类
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = false)]
        public string folder { get; set; }

        /// <summary>
        /// 来源应用（如 MIUI Notes、Huawei Notes）
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = false)]
        public string source { get; set; }

        /// <summary>
        /// 颜色
        /// </summary>
        public int color { get; set; }

        /// <summary>
        /// 便签创建时间（外部）
        /// </summary>
        public long date_created { get; set; }

        /// <summary>
        /// 便签修改时间（外部）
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
