using Com.Scm.Nas.Color;
using Com.Scm.Nas.Face;

namespace Com.Scm.Nas.Image
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                string ultraFaceModel = @"D:\workspace\Git\Nas.Net\Scm.Net\models\version-RFB-640.onnx";
                string arcFaceModel = @"D:\workspace\Git\Nas.Net\Scm.Net\models\arcfaceresnet100-11-int8.onnx";

                Console.WriteLine("============================================");
                Console.WriteLine("  图片分析测试程序");
                Console.WriteLine("============================================");
                Console.WriteLine();

                Console.WriteLine($"加载 UltraFace 模型: {ultraFaceModel}");
                Console.WriteLine($"加载 ArcFace 模型: {arcFaceModel}");
                Console.WriteLine();

                var options = new FaceRecognizerOptions
                {
                    UltraFaceInputWidth = 640,
                    UltraFaceInputHeight = 480,
                    ConfidenceThreshold = 0.5f,
                    SimilarityThreshold = 0.6f
                };

                using var analyzer = new ImageAnalyzer(ultraFaceModel, arcFaceModel, options);

                Console.WriteLine("模型加载成功！");
                Console.WriteLine();

                string targetImage = @"D:\workspace\Git\Nas.Net\Nas.Image\bin\Debug\net10.0\TestImages\image.jpg";
                string testDir = Path.GetDirectoryName(targetImage);

                Console.WriteLine($"目标测试图片: {targetImage}");
                Console.WriteLine();

                if (args.Length >= 1)
                {
                    targetImage = args[0];
                }

                if (!File.Exists(targetImage))
                {
                    Console.WriteLine($"错误: 测试图片不存在 - {targetImage}");
                    Console.WriteLine();

                    var availableImages = new List<string>();
                    if (Directory.Exists(testDir))
                    {
                        availableImages.AddRange(Directory.GetFiles(testDir, "*.png"));
                        availableImages.AddRange(Directory.GetFiles(testDir, "*.jpg"));
                        availableImages.AddRange(Directory.GetFiles(testDir, "*.jpeg"));
                    }

                    if (availableImages.Count > 0)
                    {
                        Console.WriteLine("可用图片:");
                        foreach (var img in availableImages)
                        {
                            Console.WriteLine($"  - {Path.GetFileName(img)}");
                        }
                    }
                    return;
                }

                await TestSingleImage(analyzer, targetImage);

                var imageFiles = new List<string>();
                if (Directory.Exists(testDir))
                {
                    imageFiles.AddRange(Directory.GetFiles(testDir, "*.png"));
                    imageFiles.AddRange(Directory.GetFiles(testDir, "*.jpg"));
                    imageFiles.AddRange(Directory.GetFiles(testDir, "*.jpeg"));
                }
                imageFiles = imageFiles.OrderBy(f => f).ToList();

                if (imageFiles.Count >= 2)
                {
                    TestFaceMatching(analyzer, imageFiles[0], imageFiles[1]);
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

        static void TestCustomImages(ImageAnalyzer analyzer, string image1, string image2)
        {
            Console.WriteLine("[测试] 自定义图片人脸比对");
            Console.WriteLine("------------------------");

            try
            {
                var faces1 = analyzer.DetectFaces(image1);
                var faces2 = analyzer.DetectFaces(image2);

                Console.WriteLine($"{Path.GetFileName(image1)}: 检测到 {faces1.Count} 张人脸");
                Console.WriteLine($"{Path.GetFileName(image2)}: 检测到 {faces2.Count} 张人脸");

                if (faces1.Count > 0 && faces2.Count > 0)
                {
                    var result = analyzer.MatchFaces(image1, image2);
                    Console.WriteLine($"相似度={result.Similarity:F4}, 匹配={(result.IsMatch ? "是" : "否")}");
                }

                string output1 = "detected_" + Path.GetFileName(image1);
                string output2 = "detected_" + Path.GetFileName(image2);
                analyzer.DrawFaceBoxes(image1, output1);
                analyzer.DrawFaceBoxes(image2, output2);
                Console.WriteLine($"已生成检测图片: {output1}, {output2}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"测试失败 - {ex.Message}");
            }
        }

        static void TestFaceDetection(ImageAnalyzer analyzer, List<string> imageFiles)
        {
            Console.WriteLine("[测试1] 人脸检测");
            Console.WriteLine("------------------");

            foreach (var imagePath in imageFiles)
            {
                try
                {
                    var faces = analyzer.DetectFaces(imagePath);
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

        static void TestFaceMatching(ImageAnalyzer analyzer, string image1, string image2)
        {
            Console.WriteLine("[测试2] 人脸比对");
            Console.WriteLine("------------------");

            try
            {
                var result = analyzer.MatchFaces(image1, image2);
                Console.WriteLine($"{Path.GetFileName(image1)} vs {Path.GetFileName(image2)}: " +
                    $"相似度={result.Similarity:F4}, 匹配={(result.IsMatch ? "是" : "否")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"比对失败 - {ex.Message}");
            }
            Console.WriteLine();
        }

        static void TestDrawFaceBoxes(ImageAnalyzer analyzer, string inputPath, string outputPath)
        {
            Console.WriteLine("[测试3] 绘制人脸框");
            Console.WriteLine("------------------");

            try
            {
                analyzer.DrawFaceBoxes(inputPath, outputPath);
                Console.WriteLine($"已生成: {outputPath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"绘制失败 - {ex.Message}");
            }
            Console.WriteLine();
        }

        static void TestColorAnalysis(ImageAnalyzer analyzer, List<string> imageFiles)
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
                    var colors = analyzer.GetTopColors(imagePath, options);
                    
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

        static async Task TestExifAnalysis(ImageAnalyzer analyzer, List<string> imageFiles)
        {
            Console.WriteLine("[测试5] EXIF信息读取");
            Console.WriteLine("------------------");

            foreach (var imagePath in imageFiles)
            {
                try
                {
                    Console.WriteLine($"{Path.GetFileName(imagePath)}:");
                    
                    var exif = analyzer.ReadExif(imagePath);
                    
                    if (!string.IsNullOrEmpty(exif.Make))
                        Console.WriteLine($"  相机品牌: {exif.Make}");
                    if (!string.IsNullOrEmpty(exif.Model))
                        Console.WriteLine($"  相机型号: {exif.Model}");
                    if (!string.IsNullOrEmpty(exif.DateTimeOriginal))
                        Console.WriteLine($"  拍摄时间: {exif.DateTimeOriginal}");
                    if (exif.Orientation.HasValue)
                        Console.WriteLine($"  方向: {exif.Orientation.Value}");
                    if (!string.IsNullOrEmpty(exif.ExposureTime))
                        Console.WriteLine($"  曝光时间: {exif.ExposureTime}");
                    if (exif.FNumber.HasValue)
                        Console.WriteLine($"  光圈: f/{exif.FNumber.Value:F1}");
                    if (exif.ISO.HasValue)
                        Console.WriteLine($"  ISO: {exif.ISO.Value}");
                    if (exif.FocalLength.HasValue)
                        Console.WriteLine($"  焦距: {exif.FocalLength.Value:F1}mm");

                    if (exif.Gps != null && exif.Gps.Latitude.HasValue && exif.Gps.Longitude.HasValue)
                    {
                        Console.WriteLine($"  GPS坐标: {exif.Gps.Latitude.Value:F6}, {exif.Gps.Longitude.Value:F6}");
                        Console.WriteLine($"  正在获取位置信息...");
                        
                        exif.Gps = await analyzer.GetLocationFromGpsAsync(exif.Gps.Latitude.Value, exif.Gps.Longitude.Value);
                        
                        if (!string.IsNullOrEmpty(exif.Gps.Country))
                            Console.WriteLine($"  国家: {exif.Gps.Country}");
                        if (!string.IsNullOrEmpty(exif.Gps.Province))
                            Console.WriteLine($"  省份: {exif.Gps.Province}");
                        if (!string.IsNullOrEmpty(exif.Gps.City))
                            Console.WriteLine($"  城市: {exif.Gps.City}");
                        if (!string.IsNullOrEmpty(exif.Gps.Address))
                            Console.WriteLine($"  地址: {exif.Gps.Address}");
                    }
                    else
                    {
                        Console.WriteLine($"  GPS信息: 无");
                    }

                    Console.WriteLine();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{Path.GetFileName(imagePath)}: EXIF读取失败 - {ex.Message}");
                }
            }
            Console.WriteLine();
        }

        static async Task TestImageAnalysis(ImageAnalyzer analyzer, List<string> imageFiles)
        {
            Console.WriteLine("[测试6] 综合图像分析");
            Console.WriteLine("---------------------");

            foreach (var imagePath in imageFiles)
            {
                try
                {
                    Console.WriteLine($"{Path.GetFileName(imagePath)}:");
                    
                    var result = await analyzer.AnalyzeImageAsync(imagePath);
                    
                    Console.WriteLine($"  人脸数: {result.Faces?.Count ?? 0}");
                    Console.WriteLine($"  主要颜色数: {result.Colors?.Count ?? 0}");
                    
                    if (result.Exif?.Gps != null && result.Exif.Gps.Latitude.HasValue)
                    {
                        Console.WriteLine($"  GPS: {result.Exif.Gps.Latitude.Value:F6}, {result.Exif.Gps.Longitude.Value:F6}");
                        Console.WriteLine($"  位置: {result.Exif.Gps.Country} {result.Exif.Gps.Province} {result.Exif.Gps.City}");
                    }

                    Console.WriteLine();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{Path.GetFileName(imagePath)}: 分析失败 - {ex.Message}");
                }
            }
            Console.WriteLine();
        }

        static async Task TestSingleImage(ImageAnalyzer analyzer, string imagePath)
        {
            Console.WriteLine("[测试] 使用 image.jpg 验证三大功能");
            Console.WriteLine("=================================");
            Console.WriteLine($"测试图片: {Path.GetFileName(imagePath)}");
            Console.WriteLine($"文件大小: {new FileInfo(imagePath).Length / 1024 / 1024:F2} MB");
            Console.WriteLine();

            Console.WriteLine("[功能1] 人脸识别");
            Console.WriteLine("------------------");
            try
            {
                var faces = analyzer.DetectFaces(imagePath);
                Console.WriteLine($"检测到 {faces.Count} 张人脸");

                for (int i = 0; i < faces.Count; i++)
                {
                    var face = faces[i];
                    Console.WriteLine($"  人脸{i + 1}: 置信度={face.Confidence:F4}, " +
                        $"位置=({face.BoundingBox.X:F0},{face.BoundingBox.Y:F0}) " +
                        $"尺寸={face.BoundingBox.Width:F0}x{face.BoundingBox.Height:F0}");
                }

                if (faces.Count > 0)
                {
                    var features = analyzer.ExtractAllFaceFeatures(imagePath);
                    Console.WriteLine($"提取到 {features.Count} 个人脸特征向量");
                    if (features.Count > 0 && features[0] != null)
                    {
                        Console.WriteLine($"特征向量维度: {features[0].Length}");
                    }

                    string outputPath = Path.Combine(Path.GetDirectoryName(imagePath), "detected_" + Path.GetFileName(imagePath));
                    analyzer.DrawFaceBoxes(imagePath, outputPath);
                    Console.WriteLine($"已生成带人脸框的图片: {Path.GetFileName(outputPath)}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"人脸识别失败: {ex.Message}");
            }
            Console.WriteLine();

            Console.WriteLine("[功能2] 颜色分析");
            Console.WriteLine("------------------");
            try
            {
                var options = new ColorAnalysisOptions
                {
                    Count = 10,
                    QuantizationLevel = 64,
                    ColorMergeThreshold = 15,
                    MinPercentage = 0.5f,
                    EnableMemoryOptimization = true,
                    MaxWidth = 2048,
                    MaxHeight = 2048
                };
                var colors = analyzer.GetTopColors(imagePath, options);

                Console.WriteLine($"提取到 {colors.Count} 个主要颜色:");
                for (int i = 0; i < colors.Count; i++)
                {
                    var color = colors[i];
                    Console.WriteLine($"  {i + 1}. {color.Name} ({color.Hex}) - {color.Percentage:F2}%");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"颜色分析失败: {ex.Message}");
            }
            Console.WriteLine();

            Console.WriteLine("[功能3] EXIF信息读取");
            Console.WriteLine("------------------");
            try
            {
                var exif = analyzer.ReadExif(imagePath);

                if (!string.IsNullOrEmpty(exif.Make))
                    Console.WriteLine($"  相机品牌: {exif.Make}");
                if (!string.IsNullOrEmpty(exif.Model))
                    Console.WriteLine($"  相机型号: {exif.Model}");
                if (!string.IsNullOrEmpty(exif.DateTimeOriginal))
                    Console.WriteLine($"  拍摄时间: {exif.DateTimeOriginal}");
                if (!string.IsNullOrEmpty(exif.Software))
                    Console.WriteLine($"  软件: {exif.Software}");
                if (exif.Orientation.HasValue)
                    Console.WriteLine($"  方向: {exif.Orientation.Value}");
                if (!string.IsNullOrEmpty(exif.ExposureTime))
                    Console.WriteLine($"  曝光时间: {exif.ExposureTime}");
                if (exif.FNumber.HasValue)
                    Console.WriteLine($"  光圈: f/{exif.FNumber.Value:F1}");
                if (exif.ISO.HasValue)
                    Console.WriteLine($"  ISO: {exif.ISO.Value}");
                if (exif.FocalLength.HasValue)
                    Console.WriteLine($"  焦距: {exif.FocalLength.Value:F1}mm");
                if (exif.ImageWidth.HasValue && exif.ImageHeight.HasValue)
                    Console.WriteLine($"  图像尺寸: {exif.ImageWidth.Value}x{exif.ImageHeight.Value}");

                if (exif.Gps != null && exif.Gps.Latitude.HasValue && exif.Gps.Longitude.HasValue)
                {
                    Console.WriteLine($"  GPS坐标: {exif.Gps.Latitude.Value:F6}, {exif.Gps.Longitude.Value:F6}");
                    Console.WriteLine($"  正在获取位置信息...");

                    exif.Gps = await analyzer.GetLocationFromGpsAsync(exif.Gps.Latitude.Value, exif.Gps.Longitude.Value);

                    if (!string.IsNullOrEmpty(exif.Gps.Country))
                        Console.WriteLine($"  国家: {exif.Gps.Country}");
                    if (!string.IsNullOrEmpty(exif.Gps.Province))
                        Console.WriteLine($"  省份: {exif.Gps.Province}");
                    if (!string.IsNullOrEmpty(exif.Gps.City))
                        Console.WriteLine($"  城市: {exif.Gps.City}");
                    if (!string.IsNullOrEmpty(exif.Gps.Address))
                        Console.WriteLine($"  地址: {exif.Gps.Address}");
                }
                else
                {
                    Console.WriteLine($"  GPS信息: 无");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"EXIF读取失败: {ex.Message}");
            }
            Console.WriteLine();

            Console.WriteLine("[功能4] 综合图像分析");
            Console.WriteLine("------------------");
            try
            {
                var result = await analyzer.AnalyzeImageAsync(imagePath);

                Console.WriteLine($"  人脸数: {result.Faces?.Count ?? 0}");
                Console.WriteLine($"  主要颜色数: {result.Colors?.Count ?? 0}");

                if (result.Exif != null)
                {
                    Console.WriteLine($"  相机: {result.Exif.Make} {result.Exif.Model}");
                    if (result.Exif.Gps != null && result.Exif.Gps.Latitude.HasValue)
                    {
                        Console.WriteLine($"  GPS: {result.Exif.Gps.Latitude.Value:F6}, {result.Exif.Gps.Longitude.Value:F6}");
                        Console.WriteLine($"  位置: {result.Exif.Gps.Country} {result.Exif.Gps.Province} {result.Exif.Gps.City}");
                    }
                }

                Console.WriteLine("  综合分析完成！");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"综合分析失败: {ex.Message}");
            }
            Console.WriteLine();
        }
    }
}
