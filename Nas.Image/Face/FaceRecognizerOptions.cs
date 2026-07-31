namespace Com.Scm.Nas.Face
{
    public class FaceRecognizerOptions
    {
        public int UltraFaceInputWidth { get; set; } = 640;
        public int UltraFaceInputHeight { get; set; } = 480;
        public float ConfidenceThreshold { get; set; } = 0.5f;
        public float SimilarityThreshold { get; set; } = 0.6f;
        public float NmsThreshold { get; set; } = 0.4f;
        public int ArcFaceInputSize { get; set; } = 112;

        /// <summary>
        /// 输入图像的最大长边尺寸（像素）。默认 1920，设为 0 表示不缩放。
        /// </summary>
        /// <remarks>
        /// 加载图像后若长边超过此值，会先等比缩放再送入检测/识别模型，以降低内存占用并加快处理速度。
        /// 注意：缩放过小可能导致小人脸漏检，建议保留 ≥ 1280。
        /// </remarks>
        public int MaxImageDimension { get; set; } = 1920;
    }
}
