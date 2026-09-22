using Com.Scm.Dto;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Doc.Image
{
    public class NasDocImageFaceGroupDto : ScmDataDto
    {
        /// <summary>
        /// 分组名称（可手动命名）
        /// </summary>
        [StringLength(128)]
        public string namec { get; set; }

        /// <summary>
        /// 人脸数量
        /// </summary>
        public int qty { get; set; }

        /// <summary>
        /// 代表性人脸ID
        /// </summary>
        public long face_id { get; set; }

        /// <summary>
        /// 封面人像
        /// </summary>
        [StringLength(32)]
        public string cover { get; set; }
    }
}
