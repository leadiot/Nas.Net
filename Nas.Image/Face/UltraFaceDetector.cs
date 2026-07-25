using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Collections.Generic;

namespace Com.Scm.Nas.Face
{
    public class UltraFaceDetector : IDisposable
    {
        private InferenceSession _session;
        private int _inputWidth;
        private int _inputHeight;
        private float _confidenceThreshold;
        private float _nmsThreshold;

        public UltraFaceDetector(string modelPath, int inputWidth = 320, int inputHeight = 240, 
            float confidenceThreshold = 0.5f, float nmsThreshold = 0.4f)
        {
            _inputWidth = inputWidth;
            _inputHeight = inputHeight;
            _confidenceThreshold = confidenceThreshold;
            _nmsThreshold = nmsThreshold;
            
            var sessionOptions = new SessionOptions();
            sessionOptions.LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR;
            _session = new InferenceSession(modelPath, sessionOptions);
        }

        public List<FaceDetectionResult> Detect(Image<Rgb24> image)
        {
            var (inputTensor, scaleX, scaleY, padLeft, padTop) = Preprocess(image);
            
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input", inputTensor)
            };

            using var outputs = _session.Run(inputs);
            
            var boxes = outputs.First(o => o.Name == "boxes").AsTensor<float>();
            var scores = outputs.First(o => o.Name == "scores").AsTensor<float>();
            
            return Postprocess(boxes, scores, scaleX, scaleY, padLeft, padTop, image.Width, image.Height);
        }

        private (Tensor<float>, float, float, float, float) Preprocess(Image<Rgb24> image)
        {
            var (scaledImage, scaleX, scaleY, padLeft, padTop) = ResizeAndPad(image, _inputWidth, _inputHeight);
            
            var tensor = new DenseTensor<float>(new[] { 1, 3, _inputHeight, _inputWidth });
            
            scaledImage.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < _inputHeight; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < _inputWidth; x++)
                    {
                        tensor[0, 0, y, x] = row[x].R / 255.0f;
                        tensor[0, 1, y, x] = row[x].G / 255.0f;
                        tensor[0, 2, y, x] = row[x].B / 255.0f;
                    }
                }
            });

            return (tensor, scaleX, scaleY, padLeft, padTop);
        }

        private (Image<Rgb24>, float, float, float, float) ResizeAndPad(Image<Rgb24> image, int targetWidth, int targetHeight)
        {
            float scale = Math.Min((float)targetWidth / image.Width, (float)targetHeight / image.Height);
            int scaledWidth = (int)(image.Width * scale);
            int scaledHeight = (int)(image.Height * scale);
            
            int padLeft = (targetWidth - scaledWidth) / 2;
            int padTop = (targetHeight - scaledHeight) / 2;
            
            var resized = image.Clone(ctx => ctx.Resize(scaledWidth, scaledHeight));
            var result = new Image<Rgb24>(targetWidth, targetHeight);
            
            CopyAndPadImage(resized, result, padLeft, padTop, scaledWidth, scaledHeight, targetWidth, targetHeight);
            
            return (result, scale, scale, padLeft, padTop);
        }

        private void CopyAndPadImage(Image<Rgb24> source, Image<Rgb24> dest, int padLeft, int padTop, 
            int sourceWidth, int sourceHeight, int destWidth, int destHeight)
        {
            var sourcePixels = new Rgb24[sourceWidth * sourceHeight];
            int idx = 0;
            source.ProcessPixelRows(srcAccessor =>
            {
                for (int y = 0; y < sourceHeight; y++)
                {
                    var srcRow = srcAccessor.GetRowSpan(y);
                    for (int x = 0; x < sourceWidth; x++)
                    {
                        sourcePixels[idx++] = srcRow[x];
                    }
                }
            });

            dest.ProcessPixelRows(destAccessor =>
            {
                for (int y = 0; y < destHeight; y++)
                {
                    var destRow = destAccessor.GetRowSpan(y);
                    for (int x = 0; x < destWidth; x++)
                    {
                        if (y >= padTop && y < padTop + sourceHeight && x >= padLeft && x < padLeft + sourceWidth)
                        {
                            int srcIdx = (y - padTop) * sourceWidth + (x - padLeft);
                            destRow[x] = sourcePixels[srcIdx];
                        }
                        else
                        {
                            destRow[x] = new Rgb24(0, 0, 0);
                        }
                    }
                }
            });
        }

        private List<FaceDetectionResult> Postprocess(Tensor<float> boxes, Tensor<float> scores, 
            float scaleX, float scaleY, float padLeft, float padTop, int originalWidth, int originalHeight)
        {
            var results = new List<FaceDetectionResult>();
            
            var scoresArray = scores.ToArray();
            var boxesArray = boxes.ToArray();
            
            int numDetections = (int)(scoresArray.Length / 2);
            
            for (int i = 0; i < numDetections; i++)
            {
                float faceScore = scoresArray[i * 2 + 1];
                
                if (faceScore >= _confidenceThreshold)
                {
                    float x1 = boxesArray[i * 4] * _inputWidth;
                    float y1 = boxesArray[i * 4 + 1] * _inputHeight;
                    float x2 = boxesArray[i * 4 + 2] * _inputWidth;
                    float y2 = boxesArray[i * 4 + 3] * _inputHeight;
                    
                    x1 = (x1 - padLeft) / scaleX;
                    y1 = (y1 - padTop) / scaleY;
                    x2 = (x2 - padLeft) / scaleX;
                    y2 = (y2 - padTop) / scaleY;
                    
                    float minX = Math.Max(0, Math.Min(x1, x2));
                    float maxX = Math.Min(originalWidth - 1, Math.Max(x1, x2));
                    float minY = Math.Max(0, Math.Min(y1, y2));
                    float maxY = Math.Min(originalHeight - 1, Math.Max(y1, y2));
                    
                    float width = maxX - minX;
                    float height = maxY - minY;
                    
                    if (width > 0 && height > 0)
                    {
                        results.Add(new FaceDetectionResult
                        {
                            BoundingBox = new RectangleF(minX, minY, width, height),
                            Confidence = faceScore
                        });
                    }
                }
            }
            
            return NonMaxSuppression(results, _nmsThreshold);
        }

        private List<FaceDetectionResult> NonMaxSuppression(List<FaceDetectionResult> detections, float threshold)
        {
            if (detections.Count == 0) return detections;
            
            var sorted = detections.OrderByDescending(d => d.Confidence).ToList();
            var keep = new bool[sorted.Count];
            Array.Fill(keep, true);
            
            for (int i = 0; i < sorted.Count; i++)
            {
                if (!keep[i]) continue;
                
                var box1 = sorted[i].BoundingBox;
                
                for (int j = i + 1; j < sorted.Count; j++)
                {
                    if (keep[j])
                    {
                        var box2 = sorted[j].BoundingBox;
                        if (CalculateIoU(box1, box2) > threshold)
                        {
                            keep[j] = false;
                        }
                    }
                }
            }
            
            return sorted.Where((_, i) => keep[i]).ToList();
        }

        private float CalculateIoU(RectangleF box1, RectangleF box2)
        {
            float x1 = Math.Max(box1.X, box2.X);
            float y1 = Math.Max(box1.Y, box2.Y);
            float x2 = Math.Min(box1.X + box1.Width, box2.X + box2.Width);
            float y2 = Math.Min(box1.Y + box1.Height, box2.Y + box2.Height);
            
            float intersection = Math.Max(0, x2 - x1) * Math.Max(0, y2 - y1);
            float area1 = box1.Width * box1.Height;
            float area2 = box2.Width * box2.Height;
            
            return intersection / (area1 + area2 - intersection);
        }

        public void Dispose()
        {
            _session?.Dispose();
        }
    }
}