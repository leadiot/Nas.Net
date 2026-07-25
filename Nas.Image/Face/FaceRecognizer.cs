using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Com.Scm.Nas.Face
{
    public class FaceRecognizer : IDisposable
    {
        private UltraFaceDetector _detector;
        private ArcFaceRecognizer _recognizer;
        private float _similarityThreshold;

        public FaceRecognizer(string ultraFaceModelPath, string arcFaceModelPath,
            int ultraFaceInputWidth = 320, int ultraFaceInputHeight = 240,
            float confidenceThreshold = 0.5f, float nmsThreshold = 0.4f,
            int arcFaceInputSize = 112, float similarityThreshold = 0.6f)
        {
            _detector = new UltraFaceDetector(ultraFaceModelPath, ultraFaceInputWidth, ultraFaceInputHeight,
                confidenceThreshold, nmsThreshold);
            _recognizer = new ArcFaceRecognizer(arcFaceModelPath, arcFaceInputSize);
            _similarityThreshold = similarityThreshold;
        }

        public List<FaceDetectionResult> DetectFaces(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            return DetectFaces(image);
        }

        public List<FaceDetectionResult> DetectFaces(Image<Rgb24> image)
        {
            return _detector.Detect(image);
        }

        public float[] ExtractFaceFeature(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            return ExtractFaceFeature(image);
        }

        public float[] ExtractFaceFeature(Image<Rgb24> image)
        {
            var faces = _detector.Detect(image);
            if (faces.Count == 0)
                return null;

            var largestFace = faces.OrderByDescending(f => f.BoundingBox.Width * f.BoundingBox.Height).First();
            return _recognizer.ExtractFeature(image, largestFace.BoundingBox);
        }

        public List<float[]> ExtractAllFaceFeatures(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            return ExtractAllFaceFeatures(image);
        }

        public List<float[]> ExtractAllFaceFeatures(Image<Rgb24> image)
        {
            var faces = _detector.Detect(image);
            var features = new List<float[]>();
            
            foreach (var face in faces)
            {
                var feature = _recognizer.ExtractFeature(image, face.BoundingBox);
                features.Add(feature);
            }
            
            return features;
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
            using var sourceImage = SixLabors.ImageSharp.Image.Load<Rgb24>(sourceImagePath);
            using var targetImage = SixLabors.ImageSharp.Image.Load<Rgb24>(targetImagePath);
            return MatchFaces(sourceImage, targetImage);
        }

        public FaceMatchResult MatchFaces(Image<Rgb24> sourceImage, Image<Rgb24> targetImage)
        {
            var sourceFeatures = ExtractAllFaceFeatures(sourceImage);
            var targetFeatures = ExtractAllFaceFeatures(targetImage);
            
            if (sourceFeatures.Count == 0 || targetFeatures.Count == 0)
            {
                return new FaceMatchResult
                {
                    Similarity = 0,
                    IsMatch = false
                };
            }

            float maxSimilarity = 0;
            int sourceIdx = 0;
            int targetIdx = 0;

            for (int i = 0; i < sourceFeatures.Count; i++)
            {
                for (int j = 0; j < targetFeatures.Count; j++)
                {
                    float similarity = CalculateSimilarity(sourceFeatures[i], targetFeatures[j]);
                    if (similarity > maxSimilarity)
                    {
                        maxSimilarity = similarity;
                        sourceIdx = i;
                        targetIdx = j;
                    }
                }
            }

            var sourceFaces = _detector.Detect(sourceImage);
            var targetFaces = _detector.Detect(targetImage);

            return new FaceMatchResult
            {
                Similarity = maxSimilarity,
                IsMatch = maxSimilarity >= _similarityThreshold,
                SourceFace = sourceFaces[sourceIdx],
                TargetFace = targetFaces[targetIdx]
            };
        }

        public void DrawFaceBoxes(string imagePath, string outputPath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            DrawFaceBoxes(image);
            
            string extension = Path.GetExtension(outputPath).ToLower();
            if (extension == ".jpg" || extension == ".jpeg")
            {
                image.Save(outputPath, new JpegEncoder { Quality = 90 });
            }
            else
            {
                image.Save(outputPath, new PngEncoder());
            }
        }

        public void DrawFaceBoxes(Image<Rgb24> image)
        {
            var faces = _detector.Detect(image);
            
            foreach (var face in faces)
            {
                DrawRectangle(image, face.BoundingBox, SixLabors.ImageSharp.Color.Red);
            }
        }

        public List<Image<Rgb24>> CropFaces(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            return CropFaces(image);
        }

        public List<Image<Rgb24>> CropFaces(Image<Rgb24> image)
        {
            var faces = _detector.Detect(image);
            var croppedFaces = new List<Image<Rgb24>>();
            
            foreach (var face in faces)
            {
                var rect = face.BoundingBox;
                int x = Math.Max(0, (int)rect.X);
                int y = Math.Max(0, (int)rect.Y);
                int width = Math.Min(image.Width - x, (int)rect.Width);
                int height = Math.Min(image.Height - y, (int)rect.Height);
                
                if (width > 0 && height > 0)
                {
                    using var tempImage = image.Clone();
                    tempImage.Mutate(ctx => ctx.Crop(new Rectangle(x, y, width, height)));
                    var cropped = tempImage.Clone();
                    croppedFaces.Add(cropped);
                }
            }
            
            return croppedFaces;
        }

        public void CropAndSaveFaces(string imagePath, string outputDirectory)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            CropAndSaveFaces(image, outputDirectory, Path.GetFileNameWithoutExtension(imagePath));
        }

        public void CropAndSaveFaces(Image<Rgb24> image, string outputDirectory, string baseFileName)
        {
            var faces = _detector.Detect(image);
            
            if (!Directory.Exists(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }
            
            for (int i = 0; i < faces.Count; i++)
            {
                var face = faces[i];
                var rect = face.BoundingBox;
                int x = Math.Max(0, (int)rect.X);
                int y = Math.Max(0, (int)rect.Y);
                int width = Math.Min(image.Width - x, (int)rect.Width);
                int height = Math.Min(image.Height - y, (int)rect.Height);
                
                if (width > 0 && height > 0)
                {
                    string outputPath = Path.Combine(outputDirectory, $"{baseFileName}_face_{i + 1}.jpg");
                    using var cropped = image.Clone();
                    cropped.Mutate(ctx => ctx.Crop(new Rectangle(x, y, width, height)));
                    cropped.Save(outputPath, new JpegEncoder { Quality = 90 });
                }
            }
        }

        private void DrawRectangle(Image<Rgb24> image, RectangleF rect, SixLabors.ImageSharp.Color color)
        {
            int x1 = (int)rect.X;
            int y1 = (int)rect.Y;
            int x2 = (int)(rect.X + rect.Width);
            int y2 = (int)(rect.Y + rect.Height);
            
            image.ProcessPixelRows(accessor =>
            {
                for (int y = y1; y <= y2 && y < image.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    if (y == y1 || y == y2)
                    {
                        for (int x = x1; x <= x2 && x < image.Width; x++)
                        {
                            row[x] = color;
                        }
                    }
                    else
                    {
                        if (x1 >= 0 && x1 < image.Width) row[x1] = color;
                        if (x2 >= 0 && x2 < image.Width) row[x2] = color;
                    }
                }
            });
        }

        public void Dispose()
        {
            _detector?.Dispose();
            _recognizer?.Dispose();
        }
    }
}