using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Com.Scm.Nas.Image
{
    public class FaceDetectionResult
    {
        public RectangleF BoundingBox { get; set; }
        
        public float Confidence { get; set; }
        
        public float[] Landmarks { get; set; }
        
        public float[] Embedding { get; set; }
    }

    public class FaceMatchResult
    {
        public float Similarity { get; set; }
        
        public bool IsMatch { get; set; }
        
        public FaceDetectionResult SourceFace { get; set; }
        
        public FaceDetectionResult TargetFace { get; set; }
    }
}