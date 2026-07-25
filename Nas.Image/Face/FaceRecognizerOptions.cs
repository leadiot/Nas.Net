namespace Com.Scm.Nas.Face
{
    public class FaceRecognizerOptions
    {
        public int UltraFaceInputWidth { get; set; } = 320;
        public int UltraFaceInputHeight { get; set; } = 240;
        public float ConfidenceThreshold { get; set; } = 0.5f;
        public float NmsThreshold { get; set; } = 0.4f;
        public int ArcFaceInputSize { get; set; } = 112;
        public float SimilarityThreshold { get; set; } = 0.6f;
    }
}
