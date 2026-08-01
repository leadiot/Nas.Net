using Com.Scm.Config;

namespace Com.Scm.Nas.Config
{
    public class ThumbConfig
    {
        public const string NAME = "Thumb";

        /// <summary>
        /// 缩略图最大尺寸（宽或高不超过此值），按比例缩放
        /// </summary>
        public int ThumbSize = 160;

        /// <summary>
        /// JPEG 保存质量（1-100）
        /// </summary>
        public int JpegQuality = 80;

        /// <summary>
        /// 缩略图存储路径（相对于数据目录）
        /// </summary>
        public string ThumbPath;

        public void Prepare(EnvConfig config)
        {
            if (string.IsNullOrEmpty(ThumbPath))
            {
                ThumbPath = "thumbs";
            }
            ThumbPath = config.GetDataPath(ThumbPath);
        }
    }
}
