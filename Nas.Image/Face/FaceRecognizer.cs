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
        private int _maxImageDimension;

        public FaceRecognizer(string ultraFaceModelPath, string arcFaceModelPath,
            int ultraFaceInputWidth = 320, int ultraFaceInputHeight = 240,
            float confidenceThreshold = 0.5f, float nmsThreshold = 0.4f,
            int arcFaceInputSize = 112, float similarityThreshold = 0.6f,
            int maxImageDimension = 1920)
        {
            _detector = new UltraFaceDetector(ultraFaceModelPath, ultraFaceInputWidth, ultraFaceInputHeight,
                confidenceThreshold, nmsThreshold);
            _recognizer = new ArcFaceRecognizer(arcFaceModelPath, arcFaceInputSize);
            _similarityThreshold = similarityThreshold;
            _maxImageDimension = maxImageDimension;
        }

        /// <summary>
        /// 若 <see cref="_maxImageDimension"/> 大于 0 且原图长边超过该值，则等比缩放图像。
        /// 返回缩放后的图像（若无需缩放则返回 null）及缩放比例（无缩放时为 1）。
        /// </summary>
        private (Image<Rgba32> Scaled, float Scale) PreprocessImage(Image<Rgba32> image)
        {
            if (_maxImageDimension <= 0) return (null, 1f);

            int maxDim = Math.Max(image.Width, image.Height);
            if (maxDim <= _maxImageDimension) return (null, 1f);

            float scale = (float)_maxImageDimension / maxDim;
            var scaled = image.Clone(ctx => ctx.Resize(
                (int)(image.Width * scale), (int)(image.Height * scale)));
            return (scaled, scale);
        }

        /// <summary>
        /// 将缩放图上检测到的边界框坐标还原到原图坐标系。
        /// </summary>
        private static void ScaleBackResults(List<FaceDetectionResult> results, float scale)
        {
            if (Math.Abs(scale - 1f) < 1e-6f) return;
            float inv = 1f / scale;
            for (int i = 0; i < results.Count; i++)
            {
                var box = results[i].BoundingBox;
                results[i].BoundingBox = new RectangleF(
                    box.X * inv, box.Y * inv, box.Width * inv, box.Height * inv);
            }
        }

        public List<FaceDetectionResult> DetectFaces(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(imagePath);
            return DetectFaces(image);
        }

        public List<FaceDetectionResult> DetectFaces(Image<Rgba32> image)
        {
            var (scaled, scale) = PreprocessImage(image);
            using var disposeHandle = scaled;
            var target = scaled ?? image;
            var results = _detector.Detect(target);
            ScaleBackResults(results, scale);
            return results;
        }

        public float[] ExtractFaceFeature(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(imagePath);
            return ExtractFaceFeature(image);
        }

        public float[] ExtractFaceFeature(Image<Rgba32> image)
        {
            var faces = DetectFaces(image);
            if (faces.Count == 0)
                return null;

            var largestFace = faces.OrderByDescending(f => f.BoundingBox.Width * f.BoundingBox.Height).First();
            return _recognizer.ExtractFeature(image, largestFace.BoundingBox);
        }

        public List<float[]> ExtractAllFaceFeatures(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(imagePath);
            return ExtractAllFaceFeatures(image);
        }

        public List<float[]> ExtractAllFaceFeatures(Image<Rgba32> image)
        {
            var faces = DetectFaces(image);
            return ExtractFeatures(image, faces);
        }

        /// <summary>
        /// 基于已检测到的人脸结果提取特征向量（避免重复检测）。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <param name="faces">已检测到的人脸结果列表</param>
        /// <returns>每个人脸对应的特征向量列表</returns>
        public List<float[]> ExtractFeatures(Image<Rgba32> image, List<FaceDetectionResult> faces)
        {
            var features = new List<float[]>();
            if (faces == null || faces.Count == 0)
                return features;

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
            using var sourceImage = SixLabors.ImageSharp.Image.Load<Rgba32>(sourceImagePath);
            using var targetImage = SixLabors.ImageSharp.Image.Load<Rgba32>(targetImagePath);
            return MatchFaces(sourceImage, targetImage);
        }

        public FaceMatchResult MatchFaces(Image<Rgba32> sourceImage, Image<Rgba32> targetImage)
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

            var sourceFaces = DetectFaces(sourceImage);
            var targetFaces = DetectFaces(targetImage);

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
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(imagePath);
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

        public void DrawFaceBoxes(Image<Rgba32> image)
        {
            var faces = DetectFaces(image);
            
            foreach (var face in faces)
            {
                DrawRectangle(image, face.BoundingBox, SixLabors.ImageSharp.Color.Red);
            }
        }

        public List<Image<Rgba32>> CropFaces(string imagePath)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(imagePath);
            return CropFaces(image);
        }

        public List<Image<Rgba32>> CropFaces(Image<Rgba32> image)
        {
            var faces = DetectFaces(image);
            var croppedFaces = new List<Image<Rgba32>>();
            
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
            using var image = SixLabors.ImageSharp.Image.Load<Rgba32>(imagePath);
            CropAndSaveFaces(image, outputDirectory, Path.GetFileNameWithoutExtension(imagePath));
        }

        public void CropAndSaveFaces(Image<Rgba32> image, string outputDirectory, string baseFileName)
        {
            var faces = DetectFaces(image);
            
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

        private void DrawRectangle(Image<Rgba32> image, RectangleF rect, SixLabors.ImageSharp.Color color)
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