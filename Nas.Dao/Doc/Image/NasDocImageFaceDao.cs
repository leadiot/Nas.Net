using Com.Scm.Dao;
using Com.Scm.Enums;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Image
{
    /// <summary>
    /// 人脸检测结果
    /// </summary>
    [SugarTable("nas_doc_image_face")]
    public class NasDocImageFaceDao : ScmDataDao
    {
        /// <summary>
        /// 图片分析记录ID
        /// </summary>
        [Required]
        public long analysis_id { get; set; }

        /// <summary>
        /// 人脸分组ID（同一人的多张人脸归属同一分组）
        /// </summary>
        public long? face_group_id { get; set; }

        /// <summary>
        /// 序号（同一张图中的第几张人脸）
        /// </summary>
        public int sort { get; set; }

        /// <summary>
        /// 置信度
        /// </summary>
        public float confidence { get; set; }

        /// <summary>
        /// 边界框X坐标
        /// </summary>
        public float box_x { get; set; }

        /// <summary>
        /// 边界框Y坐标
        /// </summary>
        public float box_y { get; set; }

        /// <summary>
        /// 边界框宽度
        /// </summary>
        public float box_width { get; set; }

        /// <summary>
        /// 边界框高度
        /// </summary>
        public float box_height { get; set; }

        /// <summary>
        /// 裁剪后的人脸图片路径（相对于 data 目录）
        /// </summary>
        [StringLength(512)]
        [SugarColumn(Length = 512, IsNullable = true)]
        public string face_image { get; set; }

        /// <summary>
        /// 人脸特征向量（512维float，以二进制存储）
        /// </summary>
        [SugarColumn(ColumnDataType = "blob", IsNullable = true)]
        public byte[] feature_vector { get; set; }

        /// <summary>
        /// 是否已匹配分组
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public ScmBoolEnum is_grouped { get; set; } = ScmBoolEnum.False;
    }
}
