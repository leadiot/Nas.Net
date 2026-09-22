using Com.Scm.Dvo;

namespace Com.Scm.Nas.Doc.ImageFaceGroup.Dvo
{
    public class NasDocImageFaceGroupDvo : ScmDataDvo
    {
        /// <summary>
        /// 分组名称（可手动命名）
        /// </summary>
        public string namec { get; set; }

        /// <summary>
        /// 人脸数量
        /// </summary>
        public int qty { get; set; }

        /// <summary>
        /// 封面人像
        /// </summary>
        public string cover { get; set; }

        /// <summary>
        /// 代表性人脸ID
        /// </summary>
        public long face_id { get; set; }
    }
}
