using Com.Scm.Dao;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Image
{
    /// <summary>
    /// 人脸分组（同一人的多张人脸归属同一分组）
    /// </summary>
    [SugarTable("nas_doc_image_face_group")]
    public class NasDocImageFaceGroupDao : ScmDataDao
    {
        /// <summary>
        /// 分组名称（可手动命名）
        /// </summary>
        [StringLength(100)]
        [SugarColumn(Length = 100, IsNullable = true)]
        public string group_name { get; set; }

        /// <summary>
        /// 人脸数量
        /// </summary>
        public int face_count { get; set; }

        /// <summary>
        /// 代表性人脸ID
        /// </summary>
        public long face_id { get; set; }

        /// <summary>
        /// 封面人像
        /// </summary>
        [StringLength(32)]
        [SugarColumn(Length = 32, IsNullable = true)]
        public string face_image { get; set; }
    }
}
