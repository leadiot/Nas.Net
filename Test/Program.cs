using Com.Scm.Nas;
using Com.Scm.Nas.Color;
using Com.Scm.Nas.Exif;
using Com.Scm.Nas.Face;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Test
{
    internal class Program
    {
        private const string UltraFaceModelPath = @"D:\workspace\Git\Nas.Net\Scm.Net\models\version-RFB-640.onnx";
        private const string ArcFaceModelPath = @"D:\workspace\Git\Nas.Net\Scm.Net\models\arcfaceresnet100-11-int8.onnx";
        private const string TestImagePath = @"D:\workspace\Git\Nas.Net\Nas.Image\bin\Debug\net10.0\TestImages\image.jpg";
        private const string TestImagesDir = @"D:\workspace\Git\Nas.Net\Nas.Image\bin\Debug\net10.0\TestImages";

        private static bool CanRunFaceTests => File.Exists(UltraFaceModelPath) && File.Exists(ArcFaceModelPath);
        private static bool CanRunImageTests => File.Exists(TestImagePath);

        private static int passedTests = 0;
        private static int failedTests = 0;
        private static int skippedTests = 0;

        static async Task Main(string[] args)
        {
            Console.WriteLine("============================================");
            Console.WriteLine("  ImageAnalyzer 单元测试");
            Console.WriteLine("============================================");
            Console.WriteLine();

            Console.WriteLine($"测试图片: {Path.GetFileName(TestImagePath)}");
            Console.WriteLine($"测试目录: {TestImagesDir}");
            Console.WriteLine($"人脸模型: {(CanRunFaceTests ? "可用" : "不可用")}");
            Console.WriteLine();

            await RunAllTests();

            Console.WriteLine();
            Console.WriteLine("============================================");
            Console.WriteLine($"  测试结果: 通过={passedTests}, 失败={failedTests}, 跳过={skippedTests}");
            Console.WriteLine("============================================");

            if (failedTests > 0)
                Environment.Exit(1);
        }

        static async Task RunAllTests()
        {
            await TestConstructor();
            await TestFaceRecognizerInitialization();
            await TestFaceRecognition();
            await TestColorAnalysis();
            await TestExifReading();
            await TestBatchProcessing();
            await TestEdgeCases();
        }

        static async Task TestConstructor()
        {
            Console.WriteLine("[测试组] 构造函数测试");
            Console.WriteLine("------------------------");

            Test(() =>
            {
                using var analyzer = new ImageAnalyzer();
                AssertNotNull(analyzer);
                return "Constructor_NoParams_CreatesInstance";
            });

            Test(() =>
            {
                if (!CanRunFaceTests) return Skip("模型文件不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                AssertNotNull(analyzer);
                return "Constructor_WithModelPaths_CreatesInstance";
            });

            Test(() =>
            {
                if (!CanRunFaceTests) return Skip("模型文件不存在");
                var options = new FaceRecognizerOptions
                {
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                AssertNotNull(analyzer);
                return "Constructor_WithOptions_CreatesInstance";
            });

            Console.WriteLine();
        }

        static async Task TestFaceRecognizerInitialization()
        {
            Console.WriteLine("[测试组] 人脸识别初始化测试");
            Console.WriteLine("------------------------");

            Test(() =>
            {
                if (!CanRunFaceTests) return Skip("模型文件不存在");
                using var analyzer = new ImageAnalyzer();
                analyzer.InitializeFaceRecognizer(UltraFaceModelPath, ArcFaceModelPath);
                AssertNotNull(analyzer);
                return "InitializeFaceRecognizer_ValidPaths_Succeeds";
            });

            Test(() =>
            {
                if (!CanRunFaceTests) return Skip("模型文件不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                AssertThrows<InvalidOperationException>(() => analyzer.InitializeFaceRecognizer(UltraFaceModelPath, ArcFaceModelPath));
                return "InitializeFaceRecognizer_AlreadyInitialized_ThrowsException";
            });

            Console.WriteLine();
        }

        static async Task TestFaceRecognition()
        {
            Console.WriteLine("[测试组] 人脸识别功能测试");
            Console.WriteLine("------------------------");

            Test(() =>
            {
                if (!CanRunFaceTests || !CanRunImageTests) return Skip("模型或图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var faces = analyzer.DetectFaces(TestImagePath);
                AssertNotNull(faces);
                AssertEqual(1, faces.Count);
                AssertTrue(faces[0].Confidence > 0.5);
                return "DetectFaces_SingleImage_ReturnsResults";
            });

            Test(() =>
            {
                if (!CanRunFaceTests || !CanRunImageTests) return Skip("模型或图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var feature = analyzer.ExtractFaceFeature(TestImagePath);
                AssertNotNull(feature);
                AssertEqual(512, feature.Length);
                return "ExtractFaceFeature_SingleImage_ReturnsFeature";
            });

            Test(() =>
            {
                if (!CanRunFaceTests || !CanRunImageTests) return Skip("模型或图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var features = analyzer.ExtractAllFaceFeatures(TestImagePath);
                AssertNotNull(features);
                AssertEqual(1, features.Count);
                AssertNotNull(features[0]);
                AssertEqual(512, features[0].Length);
                return "ExtractAllFaceFeatures_SingleImage_ReturnsFeatures";
            });

            Test(() =>
            {
                if (!CanRunFaceTests || !CanRunImageTests) return Skip("模型或图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var feature1 = analyzer.ExtractFaceFeature(TestImagePath);
                var feature2 = analyzer.ExtractFaceFeature(TestImagePath);
                var similarity = analyzer.CalculateSimilarity(feature1, feature2);
                AssertTrue(similarity > 0.9);
                return "CalculateSimilarity_SameFeature_ReturnsHighValue";
            });

            Test(() =>
            {
                using var analyzer = new ImageAnalyzer();
                var similarity = analyzer.CalculateSimilarity(null, null);
                AssertEqual(0f, similarity);
                return "CalculateSimilarity_NullFeatures_ReturnsZero";
            });

            Test(() =>
            {
                if (!CanRunFaceTests || !CanRunImageTests) return Skip("模型或图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var result = analyzer.MatchFaces(TestImagePath, TestImagePath);
                AssertNotNull(result);
                AssertTrue(result.IsMatch);
                AssertTrue(result.Similarity > 0.8);
                return "MatchFaces_SameImage_ReturnsMatch";
            });

            Console.WriteLine();
        }

        static async Task TestColorAnalysis()
        {
            Console.WriteLine("[测试组] 颜色分析功能测试");
            Console.WriteLine("------------------------");

            Test(() =>
            {
                if (!CanRunImageTests) return Skip("测试图片不存在");
                using var analyzer = new ImageAnalyzer();
                var colors = analyzer.GetTopColors(TestImagePath, 10, 32);
                AssertNotNull(colors);
                AssertTrue(colors.Count > 0);
                AssertTrue(colors.All(c => c.Percentage > 0));
                return "GetTopColors_SingleImage_ReturnsColors";
            });

            Test(() =>
            {
                if (!CanRunImageTests) return Skip("测试图片不存在");
                var options = new ColorAnalysisOptions
                {
                    Count = 5,
                    QuantizationLevel = 64,
                    ColorMergeThreshold = 15,
                    MinPercentage = 1f,
                    EnableMemoryOptimization = true,
                    MaxWidth = 1024,
                    MaxHeight = 1024
                };
                using var analyzer = new ImageAnalyzer();
                var colors = analyzer.GetTopColors(TestImagePath, options);
                AssertNotNull(colors);
                AssertTrue(colors.Count <= options.Count);
                return "GetTopColors_WithOptions_ReturnsColors";
            });

            Test(() =>
            {
                if (!CanRunImageTests) return Skip("测试图片不存在");
                var options = new ColorAnalysisOptions
                {
                    Count = 10,
                    EnableMemoryOptimization = true,
                    MaxWidth = 512,
                    MaxHeight = 512
                };
                using var analyzer = new ImageAnalyzer();
                var colors = analyzer.GetTopColors(TestImagePath, options);
                AssertNotNull(colors);
                AssertTrue(colors.Count > 0);
                return "GetTopColors_MemoryOptimization_LargeImage";
            });

            Console.WriteLine();
        }

        static async Task TestExifReading()
        {
            Console.WriteLine("[测试组] EXIF读取功能测试");
            Console.WriteLine("------------------------");

            Test(() =>
            {
                if (!CanRunImageTests) return Skip("测试图片不存在");
                using var analyzer = new ImageAnalyzer();
                var exif = analyzer.ReadExif(TestImagePath);
                AssertNotNull(exif);
                AssertEqual("HUAWEI", exif.Make);
                AssertEqual("ELS-AN00", exif.Model);
                AssertNotNull(exif.DateTimeOriginal);
                return "ReadExif_SingleImage_ReturnsData";
            });

            Test(() =>
            {
                if (!CanRunImageTests) return Skip("测试图片不存在");
                using var analyzer = new ImageAnalyzer();
                var exif = analyzer.ReadExif(TestImagePath);
                AssertNotNull(exif.Gps);
                AssertNotNull(exif.Gps.Latitude);
                AssertNotNull(exif.Gps.Longitude);
                AssertTrue(exif.Gps.Latitude.Value > 0);
                AssertTrue(exif.Gps.Longitude.Value > 0);
                return "ReadExif_SingleImage_HasGpsData";
            });

            Test(() =>
            {
                using var analyzer = new ImageAnalyzer();
                var gps = analyzer.GetLocationFromGpsAsync(39.9042, 116.4074).Result;
                AssertNotNull(gps);
                AssertEqual(39.9042, gps.Latitude);
                AssertEqual(116.4074, gps.Longitude);
                AssertEqual("N", gps.LatitudeRef);
                AssertEqual("E", gps.LongitudeRef);
                return "GetLocationFromGpsAsync_ValidCoordinates_ReturnsLocation";
            });

            Test(() =>
            {
                if (!CanRunImageTests) return Skip("测试图片不存在");
                using var analyzer = new ImageAnalyzer();
                var exif = analyzer.ReadExifWithLocationAsync(TestImagePath).Result;
                AssertNotNull(exif);
                AssertNotNull(exif.Gps);
                AssertNotNull(exif.Gps.Latitude);
                return "ReadExifWithLocationAsync_SingleImage_ReturnsDataWithLocation";
            });

            Test(() =>
            {
                if (!CanRunFaceTests || !CanRunImageTests) return Skip("模型或图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var result = analyzer.AnalyzeImageAsync(TestImagePath).Result;
                AssertNotNull(result);
                AssertNotNull(result.Faces);
                AssertNotNull(result.Colors);
                AssertNotNull(result.Exif);
                AssertTrue(result.Faces.Count > 0);
                AssertTrue(result.Colors.Count > 0);
                AssertNotNull(result.Exif.Make);
                return "AnalyzeImageAsync_SingleImage_ReturnsCompleteResult";
            });

            Console.WriteLine();
        }

        static async Task TestBatchProcessing()
        {
            Console.WriteLine("[测试组] 批量处理测试");
            Console.WriteLine("------------------------");

            Test(() =>
            {
                if (!CanRunFaceTests || !Directory.Exists(TestImagesDir)) return Skip("模型或测试目录不存在");
                var imageFiles = Directory.GetFiles(TestImagesDir, "*.jpg").Take(3).ToList();
                if (imageFiles.Count == 0) return Skip("没有可用图片");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                foreach (var imagePath in imageFiles)
                {
                    var faces = analyzer.DetectFaces(imagePath);
                    AssertNotNull(faces);
                }
                return "DetectFaces_BatchImages_ReturnsResults";
            });

            Test(() =>
            {
                if (!Directory.Exists(TestImagesDir)) return Skip("测试目录不存在");
                var imageFiles = Directory.GetFiles(TestImagesDir, "*.jpg").Take(3).ToList();
                if (imageFiles.Count == 0) return Skip("没有可用图片");
                using var analyzer = new ImageAnalyzer();
                foreach (var imagePath in imageFiles)
                {
                    var colors = analyzer.GetTopColors(imagePath);
                    AssertNotNull(colors);
                    AssertTrue(colors.Count > 0);
                }
                return "GetTopColors_BatchImages_ReturnsResults";
            });

            Test(() =>
            {
                if (!Directory.Exists(TestImagesDir)) return Skip("测试目录不存在");
                var imageFiles = Directory.GetFiles(TestImagesDir, "*.jpg").Take(3).ToList();
                if (imageFiles.Count == 0) return Skip("没有可用图片");
                using var analyzer = new ImageAnalyzer();
                foreach (var imagePath in imageFiles)
                {
                    var exif = analyzer.ReadExif(imagePath);
                    AssertNotNull(exif);
                }
                return "ReadExif_BatchImages_ReturnsResults";
            });

            Test(() =>
            {
                if (!CanRunFaceTests || !Directory.Exists(TestImagesDir)) return Skip("模型或测试目录不存在");
                var imageFiles = Directory.GetFiles(TestImagesDir, "*.jpg").Take(3).ToList();
                if (imageFiles.Count == 0) return Skip("没有可用图片");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                foreach (var imagePath in imageFiles)
                {
                    var result = analyzer.AnalyzeImageAsync(imagePath).Result;
                    AssertNotNull(result);
                    AssertNotNull(result.Faces);
                    AssertNotNull(result.Colors);
                    AssertNotNull(result.Exif);
                }
                return "AnalyzeImageAsync_BatchImages_ReturnsCompleteResults";
            });

            Console.WriteLine();
        }

        static async Task TestEdgeCases()
        {
            Console.WriteLine("[测试组] 边界情况测试");
            Console.WriteLine("------------------------");

            Test(() =>
            {
                using var analyzer = new ImageAnalyzer();
                return "Dispose_Analyzer_ReleasesResources";
            });

            Test(() =>
            {
                if (!CanRunFaceTests) return Skip("模型文件不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                if (CanRunImageTests)
                {
                    var faces = analyzer.DetectFaces(TestImagePath);
                    AssertNotNull(faces);
                }
                return "Dispose_AnalyzerWithFaceRecognizer_ReleasesResources";
            });

            Test(() =>
            {
                if (!CanRunFaceTests) return Skip("模型文件不存在");
                var testDir = @"D:\workspace\Git\Nas.Net\Nas.Image\TestImages";
                var beijingImage = Path.Combine(testDir, "beijing.jpg");
                if (!File.Exists(beijingImage)) return Skip("测试图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var faces = analyzer.DetectFaces(beijingImage);
                AssertNotNull(faces);
                AssertEqual(0, faces.Count);
                return "DetectFaces_NoFaceImage_ReturnsEmpty";
            });

            Test(() =>
            {
                if (!CanRunFaceTests) return Skip("模型文件不存在");
                var testDir = @"D:\workspace\Git\Nas.Net\Nas.Image\TestImages";
                var beijingImage = Path.Combine(testDir, "beijing.jpg");
                var shanghaiImage = Path.Combine(testDir, "shanghai.jpg");
                if (!File.Exists(beijingImage) || !File.Exists(shanghaiImage)) return Skip("测试图片不存在");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                var result = analyzer.MatchFaces(beijingImage, shanghaiImage);
                AssertNotNull(result);
                AssertFalse(result.IsMatch);
                AssertEqual(0, result.Similarity);
                return "MatchFaces_NoFaceImages_ReturnsNoMatch";
            });

            Test(() =>
            {
                if (!CanRunFaceTests || !CanRunImageTests) return Skip("模型或图片不存在");
                var outputPath = Path.Combine(TestImagesDir, "test_draw_face.jpg");
                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };
                using var analyzer = new ImageAnalyzer(UltraFaceModelPath, ArcFaceModelPath, options);
                analyzer.DrawFaceBoxes(TestImagePath, outputPath);
                AssertTrue(File.Exists(outputPath));
                File.Delete(outputPath);
                return "DrawFaceBoxes_SingleImage_GeneratesOutput";
            });

            Console.WriteLine();
        }

        static void Test(Func<string> testFunc)
        {
            try
            {
                string testName = testFunc();
                if (testName.StartsWith("[SKIP]"))
                {
                    skippedTests++;
                    Console.WriteLine($"  [跳过] {testName.Substring(7)}");
                }
                else
                {
                    passedTests++;
                    Console.WriteLine($"  [通过] {testName}");
                }
            }
            catch (Exception ex)
            {
                failedTests++;
                Console.WriteLine($"  [失败] {ex.Message}");
            }
        }

        static string Skip(string reason)
        {
            return $"[SKIP] {reason}";
        }

        static void AssertNotNull(object obj)
        {
            if (obj == null)
                throw new Exception("AssertNotNull failed");
        }

        static void AssertEqual(object expected, object actual)
        {
            if (!object.Equals(expected, actual))
                throw new Exception($"AssertEqual failed: expected {expected}, actual {actual}");
        }

        static void AssertTrue(bool condition)
        {
            if (!condition)
                throw new Exception("AssertTrue failed");
        }

        static void AssertFalse(bool condition)
        {
            if (condition)
                throw new Exception("AssertFalse failed");
        }

        static void AssertThrows<T>(Action action) where T : Exception
        {
            try
            {
                action();
                throw new Exception($"AssertThrows<{typeof(T).Name}> failed - no exception thrown");
            }
            catch (T)
            {
            }
        }
    }
}
