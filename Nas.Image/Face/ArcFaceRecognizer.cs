using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Collections.Generic;

namespace Com.Scm.Nas.Image
{
    public class ArcFaceRecognizer : IDisposable
    {
        private InferenceSession _session;
        private int _inputSize;
        private float[] _meanValues = { 127.5f, 127.5f, 127.5f };
        private float[] _stdValues = { 127.5f, 127.5f, 127.5f };

        public ArcFaceRecognizer(string modelPath, int inputSize = 112)
        {
            _inputSize = inputSize;
            
            var sessionOptions = new SessionOptions();
            sessionOptions.LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_WARNING;
            _session = new InferenceSession(modelPath, sessionOptions);
        }

        public float[] ExtractFeature(SixLabors.ImageSharp.Image<Rgb24> image, RectangleF faceBox)
        {
            using var faceImage = CropAndResize(image, faceBox, _inputSize);
            var inputTensor = Preprocess(faceImage);
            
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("data", inputTensor)
            };

            using var outputs = _session.Run(inputs);
            var feature = outputs.First(o => o.Name == "fc1").AsTensor<float>().ToArray();
            
            return Normalize(feature);
        }

        public float[] ExtractFeature(SixLabors.ImageSharp.Image<Rgb24> faceImage)
        {
            using var resizedImage = faceImage.Clone(ctx => ctx.Resize(_inputSize, _inputSize));
            var inputTensor = Preprocess(resizedImage);
            
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("data", inputTensor)
            };

            using var outputs = _session.Run(inputs);
            var feature = outputs.First(o => o.Name == "fc1").AsTensor<float>().ToArray();
            
            return Normalize(feature);
        }

        private SixLabors.ImageSharp.Image<Rgb24> CropAndResize(SixLabors.ImageSharp.Image<Rgb24> image, RectangleF box, int targetSize)
        {
            var cropped = image.Clone(ctx =>
            {
                ctx.Crop(new Rectangle((int)box.X, (int)box.Y, (int)box.Width, (int)box.Height));
                ctx.Resize(targetSize, targetSize);
            });
            return cropped;
        }

        private Tensor<float> Preprocess(SixLabors.ImageSharp.Image<Rgb24> image)
        {
            var tensor = new DenseTensor<float>(new[] { 1, 3, _inputSize, _inputSize });
            
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < _inputSize; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < _inputSize; x++)
                    {
                        tensor[0, 0, y, x] = (row[x].R - _meanValues[0]) / _stdValues[0];
                        tensor[0, 1, y, x] = (row[x].G - _meanValues[1]) / _stdValues[1];
                        tensor[0, 2, y, x] = (row[x].B - _meanValues[2]) / _stdValues[2];
                    }
                }
            });
            
            return tensor;
        }

        private float[] Normalize(float[] feature)
        {
            float norm = 0;
            for (int i = 0; i < feature.Length; i++)
            {
                norm += feature[i] * feature[i];
            }
            norm = (float)Math.Sqrt(norm);
            
            for (int i = 0; i < feature.Length; i++)
            {
                feature[i] /= norm;
            }
            
            return feature;
        }

        public void Dispose()
        {
            _session?.Dispose();
        }
    }
}