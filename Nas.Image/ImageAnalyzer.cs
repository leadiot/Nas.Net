using Com.Scm.Nas.Color;
using Com.Scm.Nas.Exif;
using Com.Scm.Nas.Face;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Com.Scm.Nas
{
    public class ImageAnalyzer : IDisposable
    {
        private FaceRecognizer _faceRecognizer;
        private bool _faceRecognizerInitialized;
        private string _ultraFaceModelPath;
        private string _arcFaceModelPath;
        private readonly FaceRecognizerOptions _faceOptions;

        public ImageAnalyzer()
        {
            _faceOptions = new FaceRecognizerOptions();
        }

        public ImageAnalyzer(string ultraFaceModelPath, string arcFaceModelPath)
        {
            _ultraFaceModelPath = ultraFaceModelPath;
            _arcFaceModelPath = arcFaceModelPath;
            _faceOptions = new FaceRecognizerOptions();
            _faceRecognizerInitialized = true;
        }

        public ImageAnalyzer(string ultraFaceModelPath, string arcFaceModelPath, FaceRecognizerOptions options)
        {
            _ultraFaceModelPath = ultraFaceModelPath;
            _arcFaceModelPath = arcFaceModelPath;
            _faceOptions = options ?? new FaceRecognizerOptions();
            _faceRecognizerInitialized = true;
        }

        private FaceRecognizer FaceRecognizer
        {
            get
            {
                if (_faceRecognizer == null)
                {
                    if (string.IsNullOrEmpty(_ultraFaceModelPath) || string.IsNullOrEmpty(_arcFaceModelPath))
                        throw new InvalidOperationException("Face recognition requires model paths to be set.");

                    _faceRecognizer = new FaceRecognizer(
                        _ultraFaceModelPath,
                        _arcFaceModelPath,
                        _faceOptions.UltraFaceInputWidth,
                        _faceOptions.UltraFaceInputHeight,
                        _faceOptions.ConfidenceThreshold,
                        _faceOptions.NmsThreshold,
                        _faceOptions.ArcFaceInputSize,
                        _faceOptions.SimilarityThreshold);
                }
                return _faceRecognizer;
            }
        }

        public void InitializeFaceRecognizer(string ultraFaceModelPath, string arcFaceModelPath)
        {
            if (_faceRecognizerInitialized)
                throw new InvalidOperationException("Face recognizer has already been initialized.");

            _ultraFaceModelPath = ultraFaceModelPath;
            _arcFaceModelPath = arcFaceModelPath;
            _faceRecognizerInitialized = true;
        }

        public List<FaceDetectionResult> DetectFaces(string imagePath)
        {
            return FaceRecognizer.DetectFaces(imagePath);
        }

        public List<FaceDetectionResult> DetectFaces(Image<Rgb24> image)
        {
            return FaceRecognizer.DetectFaces(image);
        }

        public float[] ExtractFaceFeature(string imagePath)
        {
            return FaceRecognizer.ExtractFaceFeature(imagePath);
        }

        public float[] ExtractFaceFeature(Image<Rgb24> image)
        {
            return FaceRecognizer.ExtractFaceFeature(image);
        }

        public List<float[]> ExtractAllFaceFeatures(string imagePath)
        {
            return FaceRecognizer.ExtractAllFaceFeatures(imagePath);
        }

        public List<float[]> ExtractAllFaceFeatures(Image<Rgb24> image)
        {
            return FaceRecognizer.ExtractAllFaceFeatures(image);
        }

        public float CalculateSimilarity(float[] feature1, float[] feature2)
        {
            if (feature1 == null || feature2 == null)
                return 0;

            float dotProduct = 0;
            for (int i = 0; i < feature1.Length && i < feature2.Length; i++)
            {
                dotProduct += feature1[i] * feature2[i];
            }

            return dotProduct;
        }

        public FaceMatchResult MatchFaces(string sourceImagePath, string targetImagePath)
        {
            return FaceRecognizer.MatchFaces(sourceImagePath, targetImagePath);
        }

        public FaceMatchResult MatchFaces(Image<Rgb24> sourceImage, Image<Rgb24> targetImage)
        {
            return FaceRecognizer.MatchFaces(sourceImage, targetImage);
        }

        public void DrawFaceBoxes(string imagePath, string outputPath)
        {
            FaceRecognizer.DrawFaceBoxes(imagePath, outputPath);
        }

        public void DrawFaceBoxes(Image<Rgb24> image)
        {
            FaceRecognizer.DrawFaceBoxes(image);
        }

        public List<ColorResult> GetTopColors(string imagePath, int count = 10, int quantizationLevel = 32)
        {
            return ColorAnalyzer.GetTopColors(imagePath, count, quantizationLevel);
        }

        public List<ColorResult> GetTopColors(Image<Rgb24> image, int count = 10, int quantizationLevel = 32)
        {
            return ColorAnalyzer.GetTopColors(image, count, quantizationLevel);
        }

        public List<ColorResult> GetTopColors(string imagePath, ColorAnalysisOptions options)
        {
            return ColorAnalyzer.GetTopColors(imagePath, options);
        }

        public List<ColorResult> GetTopColors(Image<Rgb24> image, ColorAnalysisOptions options)
        {
            return ColorAnalyzer.GetTopColors(image, options);
        }

        public ExifData ReadExif(string imagePath)
        {
            return ExifReader.ReadExif(imagePath);
        }

        public ExifData ReadExif(SixLabors.ImageSharp.Image image)
        {
            return ExifReader.ReadExif(image);
        }

        public GpsData ReadGpsData(SixLabors.ImageSharp.Metadata.Profiles.Exif.ExifProfile profile)
        {
            return ExifReader.ReadGpsData(profile);
        }

        public async Task<GpsData> GetLocationFromGpsAsync(double latitude, double longitude)
        {
            return await ExifReader.GetLocationFromGpsAsync(latitude, longitude);
        }

        public async Task<ExifData> ReadExifWithLocationAsync(string imagePath)
        {
            return await ExifReader.ReadExifWithLocationAsync(imagePath);
        }

        public async Task<ImageAnalysisResult> AnalyzeImageAsync(string imagePath)
        {
            var result = new ImageAnalysisResult();

            try
            {
                result.Faces = DetectFaces(imagePath);
            }
            catch
            {
                result.Faces = new List<FaceDetectionResult>();
            }

            try
            {
                result.Colors = GetTopColors(imagePath);
            }
            catch
            {
                result.Colors = new List<ColorResult>();
            }

            try
            {
                result.Exif = await ReadExifWithLocationAsync(imagePath);
            }
            catch
            {
                result.Exif = null;
            }

            return result;
        }

        public void Dispose()
        {
            if (_faceRecognizerInitialized)
            {
                _faceRecognizer?.Dispose();
                _faceRecognizerInitialized = false;
            }
        }
    }
}
