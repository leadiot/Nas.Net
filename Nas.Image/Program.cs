using Com.Scm.Nas.Color;
using Com.Scm.Nas.Face;
using Microsoft.ML.OnnxRuntime;
using System.IO;

namespace Com.Scm.Nas.Image
{
    internal class Program
    {
        static void Main(string[] args)
        {
            try
            {
                string ultraFaceModel = @"D:\workspace\Git\Nas.Net\Scm.Net\models\version-RFB-640.onnx";
                string arcFaceModel = @"D:\workspace\Git\Nas.Net\Scm.Net\models\arcfaceresnet100-11-int8.onnx";

                Console.WriteLine("============================================");
                Console.WriteLine("  人脸识别测试程序");
                Console.WriteLine("============================================");
                Console.WriteLine();

                Console.WriteLine($"加载 UltraFace 模型: {ultraFaceModel}");
                Console.WriteLine($"加载 ArcFace 模型: {arcFaceModel}");
                Console.WriteLine();

                using var recognizer = new FaceRecognizer(
                    ultraFaceModelPath: ultraFaceModel,
                    arcFaceModelPath: arcFaceModel,
                    ultraFaceInputWidth: 640,
                    ultraFaceInputHeight: 480,
                    confidenceThreshold: 0.5f,
                    similarityThreshold: 0.6f
                );

                Console.WriteLine("模型加载成功！");
                Console.WriteLine();

                string testDir = "TestImages";
                if (!Directory.Exists(testDir))
                {
                    testDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestImages");
                }
                Console.WriteLine($"扫描目录: {Path.GetFullPath(testDir)}");
                Console.WriteLine();

                if (args.Length >= 2)
                {
                    string image1 = args[0];
                    string image2 = args[1];
                    TestCustomImages(recognizer, image1, image2);
                }
                else
                {
                    var imageFiles = new List<string>();
                    if (Directory.Exists(testDir))
                    {
                        imageFiles.AddRange(Directory.GetFiles(testDir, "*.png"));
                        imageFiles.AddRange(Directory.GetFiles(testDir, "*.jpg"));
                        imageFiles.AddRange(Directory.GetFiles(testDir, "*.jpeg"));
                    }
                    imageFiles = imageFiles.OrderBy(f => f).ToList();

                    if (imageFiles.Count == 0)
                    {
                        Console.WriteLine("未找到测试图片！");
                        Console.WriteLine($"当前目录: {Directory.GetCurrentDirectory()}");
                        Console.WriteLine($"程序目录: {AppDomain.CurrentDomain.BaseDirectory}");
                        Console.WriteLine();
                        Console.WriteLine("请将人脸照片放入 TestImages 目录，或使用命令行参数指定图片路径:");
                        Console.WriteLine("  dotnet run <图片1路径> <图片2路径>");
                        return;
                    }

                    Console.WriteLine($"找到 {imageFiles.Count} 张测试图片:");
                    foreach (var img in imageFiles)
                    {
                        Console.WriteLine($"  - {Path.GetFileName(img)}");
                    }
                    Console.WriteLine();

                    TestFaceDetection(recognizer, imageFiles);

                    TestColorAnalysis(imageFiles);

                    if (imageFiles.Count >= 2)
                    {
                        TestFaceMatching(recognizer, imageFiles[0], imageFiles[1]);
                    }

                    if (imageFiles.Count > 0)
                    {
                        string lastImage = imageFiles.Last();
                        string outputPath = Path.Combine(testDir, "detected_" + Path.GetFileName(lastImage));
                        TestDrawFaceBoxes(recognizer, lastImage, outputPath);
                    }
                }

                Console.WriteLine();
                Console.WriteLine("============================================");
                Console.WriteLine("  测试完成！");
                Console.WriteLine("============================================");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"错误: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }
        }

        static void TestCustomImages(FaceRecognizer recognizer, string image1, string image2)
        {
            Console.WriteLine("[测试] 自定义图片人脸比对");
            Console.WriteLine("------------------------");

            try
            {
                var faces1 = recognizer.DetectFaces(image1);
                var faces2 = recognizer.DetectFaces(image2);

                Console.WriteLine($"{Path.GetFileName(image1)}: 检测到 {faces1.Count} 张人脸");
                Console.WriteLine($"{Path.GetFileName(image2)}: 检测到 {faces2.Count} 张人脸");

                if (faces1.Count > 0 && faces2.Count > 0)
                {
                    var result = recognizer.MatchFaces(image1, image2);
                    Console.WriteLine($"相似度={result.Similarity:F4}, 匹配={(result.IsMatch ? "是" : "否")}");
                }

                string output1 = "detected_" + Path.GetFileName(image1);
                string output2 = "detected_" + Path.GetFileName(image2);
                recognizer.DrawFaceBoxes(image1, output1);
                recognizer.DrawFaceBoxes(image2, output2);
                Console.WriteLine($"已生成检测图片: {output1}, {output2}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"测试失败 - {ex.Message}");
            }
        }

        static void TestFaceDetection(FaceRecognizer recognizer, List<string> imageFiles)
        {
            Console.WriteLine("[测试1] 人脸检测");
            Console.WriteLine("------------------");

            foreach (var imagePath in imageFiles)
            {
                try
                {
                    var faces = recognizer.DetectFaces(imagePath);
                    Console.WriteLine($"{Path.GetFileName(imagePath)}: 检测到 {faces.Count} 张人脸");

                    for (int i = 0; i < faces.Count; i++)
                    {
                        var face = faces[i];
                        Console.WriteLine($"  人脸{i + 1}: 置信度={face.Confidence:F4}, " +
                            $"位置=({face.BoundingBox.X:F0},{face.BoundingBox.Y:F0}) " +
                            $"尺寸={face.BoundingBox.Width:F0}x{face.BoundingBox.Height:F0}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{Path.GetFileName(imagePath)}: 检测失败 - {ex.Message}");
                }
            }
            Console.WriteLine();
        }

        static void TestFaceMatching(FaceRecognizer recognizer, string image1, string image2)
        {
            Console.WriteLine("[测试2] 人脸比对");
            Console.WriteLine("------------------");

            try
            {
                var result = recognizer.MatchFaces(image1, image2);
                Console.WriteLine($"{Path.GetFileName(image1)} vs {Path.GetFileName(image2)}: " +
                    $"相似度={result.Similarity:F4}, 匹配={(result.IsMatch ? "是" : "否")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"比对失败 - {ex.Message}");
            }
            Console.WriteLine();
        }

        static void TestDrawFaceBoxes(FaceRecognizer recognizer, string inputPath, string outputPath)
        {
            Console.WriteLine("[测试3] 绘制人脸框");
            Console.WriteLine("------------------");

            try
            {
                recognizer.DrawFaceBoxes(inputPath, outputPath);
                Console.WriteLine($"已生成: {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"绘制失败 - {ex.Message}");
            }
            Console.WriteLine();
        }

        static void TestColorAnalysis(List<string> imageFiles)
        {
            Console.WriteLine("[测试4] 颜色分析");
            Console.WriteLine("------------------");

            foreach (var imagePath in imageFiles)
            {
                try
                {
                    Console.WriteLine($"{Path.GetFileName(imagePath)}:");
                    
                    var options = new ColorAnalysisOptions
                    {
                        Count = 10,
                        QuantizationLevel = 64,
                        ColorMergeThreshold = 15,
                        MinPercentage = 0.5f,
                        SamplingStep = 1
                    };
                    var colors = ColorAnalyzer.GetTopColors(imagePath, options);
                    
                    Console.WriteLine("  [优化后] 前10个主要颜色");
                    for (int i = 0; i < colors.Count; i++)
                    {
                        var color = colors[i];
                        Console.WriteLine($"  {i + 1}. {color.Name} ({color.Hex}) - {color.Percentage:F2}%");
                    }
                    Console.WriteLine();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{Path.GetFileName(imagePath)}: 颜色分析失败 - {ex.Message}");
                }
            }
            Console.WriteLine();
        }
    }
}