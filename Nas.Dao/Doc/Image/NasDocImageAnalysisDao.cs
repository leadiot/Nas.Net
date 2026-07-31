using Com.Scm.Dao;
using Com.Scm.Enums;
using Com.Scm.Utils;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Image
{
    /// <summary>
    /// 图片分析记录
    /// </summary>
    [SugarTable("nas_doc_image_analysis")]
    public class NasDocImageAnalysisDao : ScmDataDao
    {
        /// <summary>
        /// 文件资源ID（关联 nas_res_file 表）
        /// </summary>
        public long res_id { get; set; }

        /// <summary>
        /// 文件路径
        /// </summary>
        [Required]
        [StringLength(1024)]
        [SugarColumn(Length = 1024)]
        public string path { get; set; }

        /// <summary>
        /// 文件名称
        /// </summary>
        [StringLength(256)]
        [SugarColumn(Length = 256)]
        public string name { get; set; }

        /// <summary>
        /// 文件哈希
        /// </summary>
        [StringLength(64)]
        [SugarColumn(Length = 64, IsNullable = true)]
        public string hash { get; set; }

        /// <summary>
        /// 文件大小
        /// </summary>
        public long size { get; set; }

        /// <summary>
        /// 图片宽度
        /// </summary>
        public int width { get; set; }

        /// <summary>
        /// 图片高度
        /// </summary>
        public int height { get; set; }

        /// <summary>
        /// 分析状态（0=待分析，1=分析中，2=已完成，3=失败）
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public AnalysisStatusEnum status { get; set; }

        /// <summary>
        /// 人脸数量
        /// </summary>
        public int face_count { get; set; }

        /// <summary>
        /// 颜色数量
        /// </summary>
        public int color_count { get; set; }

        /// <summary>
        /// EXIF信息（JSON存储）
        /// </summary>
        [SugarColumn(ColumnDataType = "text", IsNullable = true)]
        public string exif_json { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        [StringLength(1024)]
        [SugarColumn(Length = 1024, IsNullable = true)]
        public string error_message { get; set; }

        public override void PrepareCreate(long userId)
        {
            base.PrepareCreate(userId);

            status = AnalysisStatusEnum.Pending;
            face_count = 0;
            color_count = 0;
            row_status = ScmRowStatusEnum.Enabled;

            update_time = TimeUtils.GetUnixTime();
            create_time = update_time;
        }
    }

    /// <summary>
    /// 图片分析状态枚举
    /// </summary>
    public enum AnalysisStatusEnum
    {
        /// <summary>
        /// 待分析
        /// </summary>
        Pending = 0,
        /// <summary>
        /// 分析中
        /// </summary>
        Processing = 1,
        /// <summary>
        /// 已完成
        /// </summary>
        Completed = 2,
        /// <summary>
        /// 失败
        /// </summary>
        Failed = 3
    }
}
