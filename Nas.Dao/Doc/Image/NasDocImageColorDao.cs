using Com.Scm.Dao;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Image
{
    /// <summary>
    /// 图片颜色分析结果
    /// </summary>
    [SugarTable("nas_doc_image_color")]
    public class NasDocImageColorDao : ScmDataDao
    {
        /// <summary>
        /// 图片分析记录ID
        /// </summary>
        [Required]
        public long analysis_id { get; set; }

        /// <summary>
        /// 排序序号
        /// </summary>
        public int sort { get; set; }

        /// <summary>
        /// 红色通道
        /// </summary>
        public byte r { get; set; }

        /// <summary>
        /// 绿色通道
        /// </summary>
        public byte g { get; set; }

        /// <summary>
        /// 蓝色通道
        /// </summary>
        public byte b { get; set; }

        /// <summary>
        /// 颜色HEX值
        /// </summary>
        [StringLength(16)]
        [SugarColumn(Length = 16)]
        public string hex { get; set; }

        /// <summary>
        /// 颜色名称
        /// </summary>
        [StringLength(32)]
        [SugarColumn(Length = 32, IsNullable = true)]
        public string name { get; set; }

        /// <summary>
        /// 占比（百分比）
        /// </summary>
        public float percentage { get; set; }
    }
}
