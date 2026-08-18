using Com.Scm.Nas.Color;
using Com.Scm.Nas.Exif;
using Com.Scm.Nas.Face;

namespace Com.Scm.Nas
{
    public class ImageAnalysisResult
    {
        public string ImagePath { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }

        public List<FaceDetectionResult> Faces { get; set; }

        /// <summary>
        /// 每个人脸对应的特征向量（与 Faces 顺序一致）
        /// </summary>
        public List<float[]> FaceFeatures { get; set; }

        public List<ColorResult> Colors { get; set; }
        public ExifData Exif { get; set; }
    }
}
