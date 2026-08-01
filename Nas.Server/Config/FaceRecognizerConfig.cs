using Com.Scm.Config;
using Com.Scm.Nas.Face;

namespace Com.Scm.Nas.Config
{
    public class FaceRecognizerConfig : FaceRecognizerOptions
    {
        public const string NAME = "FaceRecognizer";

        public int OutputSize = 160;

        public int JpegQuality = 90;

        public float ExpandRatio = 0.2f;

        public string FaceFilePath;

        public void Prepare(EnvConfig config)
        {
            if (string.IsNullOrEmpty(FaceFilePath))
            {
                FaceFilePath = "faces";
            }
            FaceFilePath = config.GetNasPath(FaceFilePath);
            Directory.CreateDirectory(FaceFilePath);
        }

        public void LoadDefault()
        {
            UltraFaceInputWidth = 640;
            UltraFaceInputHeight = 480;
            ConfidenceThreshold = 0.5f;
            SimilarityThreshold = 0.6f;

            NmsThreshold = 0.4f;
            ArcFaceInputSize = 112;

            MaxImageDimension = 1920;

            OutputSize = 160;
            JpegQuality = 90;
            ExpandRatio = 0.2f;

            FaceFilePath = "faces";
        }
    }
}
