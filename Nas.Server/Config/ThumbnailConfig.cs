using Com.Scm.Config;

namespace Com.Scm.Nas.Config
{
    public class ThumbnailConfig
    {
        public const string NAME = "Thumbnail";

        /// <summary>
        /// 缩略图最大尺寸（宽或高不超过此值），按比例缩放
        /// </summary>
        public int ThumbSize { get; set; } = 200;

        /// <summary>
        /// 缩略图存储路径（相对于数据目录）
        /// </summary>
        public string ThumbPath { get; set; }

        /// <summary>
        /// 是否按宽度缩放（否则按高度缩放）
        /// </summary>
        public bool FitWidth { get; set; }

        public void Prepare(EnvConfig config)
        {
            if (string.IsNullOrEmpty(ThumbPath))
            {
                ThumbPath = "thumbs";
            }
            ThumbPath = config.GetNasPath(ThumbPath);
            Directory.CreateDirectory(ThumbPath);
        }
    }
}
