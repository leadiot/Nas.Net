using Com.Scm.Nas.Color;
using Com.Scm.Nas.Exif;
using Com.Scm.Nas.Face;
using Com.Scm.Nas.Geo;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Com.Scm.Nas
{
    /// <summary>
    /// 图像分析器，提供人脸识别、颜色分析和EXIF信息读取的统一接口。
    /// </summary>
    /// <remarks>
    /// 本类封装了三个核心功能模块：
    /// 1. 人脸识别：基于UltraFace人脸检测和ArcFace人脸比对
    /// 2. 颜色分析：提取图像的主要颜色
    /// 3. EXIF读取：读取照片的元数据和GPS位置信息
    /// 
    /// 使用示例：
    /// <code>
    /// using var analyzer = new ImageAnalyzer(ultraFaceModelPath, arcFaceModelPath);
    /// var faces = analyzer.DetectFaces(imagePath);
    /// var colors = analyzer.GetTopColors(imagePath);
    /// var exif = await analyzer.ReadExifWithLocationAsync(imagePath);
    /// var result = await analyzer.AnalyzeImageAsync(imagePath);
    /// </code>
    /// </remarks>
    public class ImageAnalyzer : IDisposable
    {
        private FaceRecognizer _faceRecognizer;
        private bool _faceRecognizerInitialized;
        private string _ultraFaceModelPath;
        private string _arcFaceModelPath;
        private readonly FaceRecognizerOptions _faceOptions;

        /// <summary>
        /// 初始化 ImageAnalyzer 的新实例，不启用人脸识别功能。
        /// </summary>
        /// <remarks>
        /// 使用此构造函数创建的实例只能使用颜色分析和EXIF读取功能。
        /// 如需使用人脸识别，需调用 <see cref="InitializeFaceRecognizer"/> 方法初始化模型路径。
        /// </remarks>
        public ImageAnalyzer()
        {
            _faceOptions = new FaceRecognizerOptions();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="options"></param>
        public ImageAnalyzer(FaceRecognizerOptions options)
        {
            _faceOptions = options;
        }

        /// <summary>
        /// 使用指定的模型路径初始化 ImageAnalyzer 的新实例，启用人脸识别功能。
        /// </summary>
        /// <param name="ultraFaceModelPath">UltraFace人脸检测模型文件路径 (.onnx)</param>
        /// <param name="arcFaceModelPath">ArcFace人脸特征提取模型文件路径 (.onnx)</param>
        /// <exception cref="FileNotFoundException">当指定的模型文件不存在时抛出</exception>
        public ImageAnalyzer(string ultraFaceModelPath, string arcFaceModelPath)
        {
            _ultraFaceModelPath = ultraFaceModelPath;
            _arcFaceModelPath = arcFaceModelPath;
            _faceOptions = new FaceRecognizerOptions();
            _faceRecognizerInitialized = true;
        }

        /// <summary>
        /// 使用指定的模型路径和配置选项初始化 ImageAnalyzer 的新实例，启用人脸识别功能。
        /// </summary>
        /// <param name="ultraFaceModelPath">UltraFace人脸检测模型文件路径 (.onnx)</param>
        /// <param name="arcFaceModelPath">ArcFace人脸特征提取模型文件路径 (.onnx)</param>
        /// <param name="options">人脸识别配置选项</param>
        /// <exception cref="FileNotFoundException">当指定的模型文件不存在时抛出</exception>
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
                        _faceOptions.SimilarityThreshold,
                        _faceOptions.MaxImageDimension);
                }
                return _faceRecognizer;
            }
        }

        /// <summary>
        /// 初始化人脸识别功能。
        /// </summary>
        /// <param name="ultraFaceModelPath">UltraFace人脸检测模型文件路径 (.onnx)</param>
        /// <param name="arcFaceModelPath">ArcFace人脸特征提取模型文件路径 (.onnx)</param>
        /// <exception cref="InvalidOperationException">当人脸识别已初始化时抛出</exception>
        public void InitializeFaceRecognizer(string ultraFaceModelPath, string arcFaceModelPath)
        {
            if (_faceRecognizerInitialized)
                throw new InvalidOperationException("Face recognizer has already been initialized.");

            _ultraFaceModelPath = ultraFaceModelPath;
            _arcFaceModelPath = arcFaceModelPath;
            _faceRecognizerInitialized = true;
        }

        /// <summary>
        /// 从图片文件中检测人脸。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <returns>人脸检测结果列表，包含每个人脸的边界框和置信度</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public List<FaceDetectionResult> DetectFaces(string imagePath)
        {
            return FaceRecognizer.DetectFaces(imagePath);
        }

        /// <summary>
        /// 从Image对象中检测人脸。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <returns>人脸检测结果列表，包含每个人脸的边界框和置信度</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public List<FaceDetectionResult> DetectFaces(Image<Rgba32> image)
        {
            return FaceRecognizer.DetectFaces(image);
        }

        /// <summary>
        /// 从图片文件中提取人脸特征向量。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <returns>人脸特征向量（512维），未检测到人脸时返回null</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public float[] ExtractFaceFeature(string imagePath)
        {
            return FaceRecognizer.ExtractFaceFeature(imagePath);
        }

        /// <summary>
        /// 从Image对象中提取人脸特征向量。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <returns>人脸特征向量（512维），未检测到人脸时返回null</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public float[] ExtractFaceFeature(Image<Rgba32> image)
        {
            return FaceRecognizer.ExtractFaceFeature(image);
        }

        /// <summary>
        /// 从图片文件中提取所有人脸的特征向量。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <returns>所有人脸特征向量列表（每个512维），未检测到人脸时返回空列表</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public List<float[]> ExtractAllFaceFeatures(string imagePath)
        {
            return FaceRecognizer.ExtractAllFaceFeatures(imagePath);
        }

        /// <summary>
        /// 从Image对象中提取所有人脸的特征向量。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <returns>所有人脸特征向量列表（每个512维），未检测到人脸时返回空列表</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public List<float[]> ExtractAllFaceFeatures(Image<Rgba32> image)
        {
            return FaceRecognizer.ExtractAllFaceFeatures(image);
        }

        /// <summary>
        /// 计算两个人脸特征向量之间的余弦相似度。
        /// </summary>
        /// <param name="feature1">第一个人脸特征向量（512维）</param>
        /// <param name="feature2">第二个人脸特征向量（512维）</param>
        /// <returns>余弦相似度值（范围：-1到1），值越大表示越相似</returns>
        /// <remarks>
        /// 余弦相似度公式：similarity = dotProduct / (||feature1|| * ||feature2||)
        /// 
        /// 相似度阈值参考：
        /// - >= 0.8：非常相似（同一人）
        /// - >= 0.6：比较相似
        /// - < 0.6：不相似
        /// </remarks>
        public float CalculateSimilarity(float[] feature1, float[] feature2)
        {
            if (feature1 == null || feature2 == null)
                return 0;

            float dotProduct = 0;
            float norm1 = 0;
            float norm2 = 0;

            int minLength = Math.Min(feature1.Length, feature2.Length);
            for (int i = 0; i < minLength; i++)
            {
                dotProduct += feature1[i] * feature2[i];
                norm1 += feature1[i] * feature1[i];
                norm2 += feature2[i] * feature2[i];
            }

            norm1 = (float)Math.Sqrt(norm1);
            norm2 = (float)Math.Sqrt(norm2);

            if (norm1 == 0 || norm2 == 0)
                return 0;

            return dotProduct / (norm1 * norm2);
        }

        /// <summary>
        /// 比对两张图片中的人脸。
        /// </summary>
        /// <param name="sourceImagePath">源图片文件路径</param>
        /// <param name="targetImagePath">目标图片文件路径</param>
        /// <returns>人脸比对结果，包含相似度和匹配状态</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public FaceMatchResult MatchFaces(string sourceImagePath, string targetImagePath)
        {
            return FaceRecognizer.MatchFaces(sourceImagePath, targetImagePath);
        }

        /// <summary>
        /// 比对两个Image对象中的人脸。
        /// </summary>
        /// <param name="sourceImage">源Image对象</param>
        /// <param name="targetImage">目标Image对象</param>
        /// <returns>人脸比对结果，包含相似度和匹配状态</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="ArgumentNullException">当sourceImage或targetImage参数为null时抛出</exception>
        public FaceMatchResult MatchFaces(Image<Rgba32> sourceImage, Image<Rgba32> targetImage)
        {
            return FaceRecognizer.MatchFaces(sourceImage, targetImage);
        }

        /// <summary>
        /// 在图片上绘制人脸检测框。
        /// </summary>
        /// <param name="imagePath">输入图片文件路径</param>
        /// <param name="outputPath">输出图片文件路径</param>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="FileNotFoundException">当指定的输入图片文件不存在时抛出</exception>
        public void DrawFaceBoxes(string imagePath, string outputPath)
        {
            FaceRecognizer.DrawFaceBoxes(imagePath, outputPath);
        }

        /// <summary>
        /// 在Image对象上绘制人脸检测框。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public void DrawFaceBoxes(Image<Rgba32> image)
        {
            FaceRecognizer.DrawFaceBoxes(image);
        }

        /// <summary>
        /// 从图片文件中裁剪人脸区域。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <returns>裁剪后的人脸图像列表，未检测到人脸时返回空列表</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public List<Image<Rgba32>> CropFaces(string imagePath)
        {
            return FaceRecognizer.CropFaces(imagePath);
        }

        /// <summary>
        /// 从Image对象中裁剪人脸区域。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <returns>裁剪后的人脸图像列表，未检测到人脸时返回空列表</returns>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public List<Image<Rgba32>> CropFaces(Image<Rgba32> image)
        {
            return FaceRecognizer.CropFaces(image);
        }

        /// <summary>
        /// 裁剪人脸区域并保存到指定目录。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <param name="outputDirectory">输出目录路径</param>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public void CropAndSaveFaces(string imagePath, string outputDirectory)
        {
            FaceRecognizer.CropAndSaveFaces(imagePath, outputDirectory);
        }

        /// <summary>
        /// 裁剪人脸区域并保存到指定目录。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <param name="outputDirectory">输出目录路径</param>
        /// <param name="baseFileName">输出文件名前缀（不含扩展名）</param>
        /// <exception cref="InvalidOperationException">当人脸识别模型未初始化时抛出</exception>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public void CropAndSaveFaces(Image<Rgba32> image, string outputDirectory, string baseFileName)
        {
            FaceRecognizer.CropAndSaveFaces(image, outputDirectory, baseFileName);
        }

        /// <summary>
        /// 从图片文件中提取主要颜色。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <param name="count">返回颜色数量，默认10</param>
        /// <param name="quantizationLevel">颜色量化级别，默认32（值越小颜色越相似）</param>
        /// <returns>主要颜色列表，按占比从高到低排序</returns>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public List<ColorResult> GetTopColors(string imagePath, int count = 10, int quantizationLevel = 32)
        {
            return ColorAnalyzer.GetTopColors(imagePath, count, quantizationLevel);
        }

        /// <summary>
        /// 从Image对象中提取主要颜色。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <param name="count">返回颜色数量，默认10</param>
        /// <param name="quantizationLevel">颜色量化级别，默认32（值越小颜色越相似）</param>
        /// <returns>主要颜色列表，按占比从高到低排序</returns>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public List<ColorResult> GetTopColors(Image<Rgba32> image, int count = 10, int quantizationLevel = 32)
        {
            return ColorAnalyzer.GetTopColors(image, count, quantizationLevel);
        }

        /// <summary>
        /// 使用自定义选项从图片文件中提取主要颜色。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <param name="options">颜色分析选项</param>
        /// <returns>主要颜色列表，按占比从高到低排序</returns>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        /// <exception cref="ArgumentNullException">当options参数为null时抛出</exception>
        public List<ColorResult> GetTopColors(string imagePath, ColorAnalysisOptions options)
        {
            return ColorAnalyzer.GetTopColors(imagePath, options);
        }

        /// <summary>
        /// 使用自定义选项从Image对象中提取主要颜色。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <param name="options">颜色分析选项</param>
        /// <returns>主要颜色列表，按占比从高到低排序</returns>
        /// <exception cref="ArgumentNullException">当image或options参数为null时抛出</exception>
        public List<ColorResult> GetTopColors(Image<Rgba32> image, ColorAnalysisOptions options)
        {
            return ColorAnalyzer.GetTopColors(image, options);
        }

        /// <summary>
        /// 从图片文件中读取EXIF信息。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <returns>EXIF数据对象，包含相机信息、拍摄参数等</returns>
        /// <exception cref="FileNotFoundException">当指定的图片文件不存在时抛出</exception>
        public ExifData ReadExif(string imagePath)
        {
            return ExifReader.ReadExif(imagePath);
        }

        /// <summary>
        /// 从Image对象中读取EXIF信息。
        /// </summary>
        /// <param name="image">Image对象</param>
        /// <returns>EXIF数据对象，包含相机信息、拍摄参数等</returns>
        /// <exception cref="ArgumentNullException">当image参数为null时抛出</exception>
        public ExifData ReadExif(SixLabors.ImageSharp.Image image)
        {
            return ExifReader.ReadExif(image);
        }

        /// <summary>
        /// 从ExifProfile中读取GPS数据。
        /// </summary>
        /// <param name="profile">ExifProfile对象</param>
        /// <returns>GPS数据对象，包含经纬度和海拔信息</returns>
        /// <exception cref="ArgumentNullException">当profile参数为null时抛出</exception>
        public GpsData ReadGpsData(SixLabors.ImageSharp.Metadata.Profiles.Exif.ExifProfile profile)
        {
            return ExifReader.ReadGpsData(profile);
        }

        /// <summary>
        /// 判断文件是否为可解码的图像格式（可读）。
        /// </summary>
        /// <param name="imagePath">文件路径</param>
        /// <returns>如果文件是可解码的图像格式返回 true；否则返回 false</returns>
        /// <remarks>
        /// 只做格式探测，不加载像素数据，速度很快。文件不存在或损坏时返回 false。
        /// 支持的格式由 ImageSharp 默认配置决定，包括 JPEG、PNG、BMP、GIF、TIFF、WebP、TGA 等。
        /// </remarks>
        public static bool IsReadableFile(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
                return false;

            try
            {
                SixLabors.ImageSharp.Image.Identify(imagePath);
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 判断文件扩展名是否为支持编码的图像格式（可写）。
        /// </summary>
        /// <param name="imagePath">文件路径或文件名</param>
        /// <returns>如果扩展名对应支持的编码格式返回 true；否则返回 false</returns>
        /// <remarks>
        /// 仅检查扩展名，不验证文件内容。用于判断是否可以保存为该格式。
        /// </remarks>
        public static bool IsWritableFile(string imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return false;

            string extension = Path.GetExtension(imagePath).TrimStart('.');
            if (string.IsNullOrEmpty(extension))
                return false;

            foreach (var format in SixLabors.ImageSharp.Configuration.Default.ImageFormats)
            {
                foreach (var ext in format.FileExtensions)
                {
                    if (string.Equals(ext, extension, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 对图片进行综合分析，包含缩略图生成、颜色分析、EXIF读取和人脸识别。
        /// </summary>
        /// <param name="imagePath">图片文件路径</param>
        /// <param name="extractFeatures">是否提取人脸特征向量（用于人脸分组/比对），默认 true</param>
        /// <param name="thumbnailPath">缩略图输出路径，为 null 时不生成缩略图</param>
        /// <param name="thumbnailSize">缩略图最大尺寸（宽或高），默认 160</param>
        /// <returns>图像分析结果，包含人脸、颜色和EXIF信息</returns>
        /// <remarks>
        /// 此方法只从磁盘加载一次图像，所有模块共享使用，避免重复解码。
        /// 单个模块失败不会影响其他模块。
        /// </remarks>
        public async Task<ImageAnalysisResult> AnalyzeImageAsync(
            string imagePath,
            bool extractFeatures = true,
            string thumbnailPath = null,
            int thumbnailSize = 160,
            bool fitWidth = false)
        {
            var result = new ImageAnalysisResult { ImagePath = imagePath };

            // 只加载一次图像，所有模块共享使用
            using var image = SixLabors.ImageSharp.Image.Load(imagePath);

            result.Width = image.Width;
            result.Height = image.Height;

            // 缩略图生成：直接使用已加载的 image，无需二次 Load
            if (!string.IsNullOrEmpty(thumbnailPath))
            {
                try
                {
                    GenerateThumbnailInternal(image, thumbnailPath, thumbnailSize, fitWidth);
                }
                catch
                {
                    // 缩略图失败不影响后续分析
                }
            }

            // 颜色分析：CloneAs<Rgba32> 后传入
            try
            {
                using var rgbaForColor = image.CloneAs<Rgba32>();
                result.Colors = GetTopColors(rgbaForColor);
            }
            catch
            {
                result.Colors = new List<ColorResult>();
            }

            // EXIF 读取：直接从 image.Metadata 读取，无需 Clone
            // 注意：仅读取原始 GPS 坐标，逆地址解析由调用方（ImageAnalysisService）通过 GeocoderService 完成
            try
            {
                result.Exif = ExifReader.ReadExif(image);
            }
            catch
            {
                result.Exif = null;
            }

            // 人脸识别：CloneAs<Rgba32> 后传入，内部仍会按 MaxImageDimension 自动缩放
            // 检测完成后根据 extractFeatures 决定是否提取特征，避免不必要的 ArcFace 推理开销
            try
            {
                using var rgbaForFace = image.CloneAs<Rgba32>();
                result.Faces = DetectFaces(rgbaForFace);
                if (extractFeatures && result.Faces.Count > 0)
                {
                    result.FaceFeatures = FaceRecognizer.ExtractFeatures(rgbaForFace, result.Faces);
                }
            }
            catch
            {
                result.Faces = new List<FaceDetectionResult>();
            }

            return result;
        }

        /// <summary>
        /// 批量分析多张图片，使用并发控制以平衡性能与内存占用。
        /// </summary>
        /// <param name="imagePaths">图片文件路径集合</param>
        /// <param name="maxConcurrency">最大并发数，默认取 <c>Environment.ProcessorCount</c>，上限为 8</param>
        /// <param name="progress">进度回调，每次处理完成一张图片时触发</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>所有图片的分析结果列表，顺序与输入一致</returns>
        /// <remarks>
        /// 单张图片失败不会中断整体处理，失败的图片会返回 <see cref="ImageAnalysisResult.Faces"/> 为空列表、
        /// <see cref="ImageAnalysisResult.Colors"/> 为空列表、<see cref="ImageAnalysisResult.Exif"/> 为 null 的结果。
        /// 若通过 <paramref name="cancellationToken"/> 取消，将抛出 <see cref="OperationCanceledException"/>。
        /// </remarks>
        public async Task<List<ImageAnalysisResult>> AnalyzeImagesAsync(
            IEnumerable<string> imagePaths,
            int? maxConcurrency = null,
            IProgress<(int Index, int Total, string FileName, ImageAnalysisResult Result)> progress = null,
            CancellationToken cancellationToken = default)
        {
            var pathList = imagePaths.ToList();
            int total = pathList.Count;
            if (total == 0) return new List<ImageAnalysisResult>();

            int concurrency = maxConcurrency.HasValue
                ? Math.Max(1, maxConcurrency.Value)
                : Math.Min(Environment.ProcessorCount, 8);

            var results = new ImageAnalysisResult[total];
            var semaphore = new SemaphoreSlim(concurrency, concurrency);

            var tasks = new Task[total];
            for (int i = 0; i < total; i++)
            {
                int index = i;
                string path = pathList[i];
                tasks[i] = Task.Run(async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
                    try
                    {
                        var result = await AnalyzeImageAsync(path).ConfigureAwait(false);
                        results[index] = result;
                        progress?.Report((index, total, path, result));
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch
                    {
                        results[index] = new ImageAnalysisResult
                        {
                            ImagePath = path,
                            Faces = new List<FaceDetectionResult>(),
                            Colors = new List<ColorResult>(),
                            Exif = null
                        };
                        progress?.Report((index, total, path, results[index]));
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }, cancellationToken);
            }

            await Task.WhenAll(tasks).ConfigureAwait(false);
            return results.ToList();
        }

        #region 缩略图生成

        /// <summary>
        /// 生成缩略图并保存到指定路径（PNG 格式，支持透明通道）。
        /// 缩略图的最大尺寸（宽或高）不超过 maxSize，并按原始比例缩放。
        /// </summary>
        /// <param name="imagePath">源图片文件路径</param>
        /// <param name="outputPath">缩略图输出文件路径</param>
        /// <param name="maxSize">最大尺寸（宽或高），默认 160</param>
        /// <param name="fitWidth">是否按宽度缩放（否则按高度缩放）</param>
        /// <returns>是否生成成功</returns>
        public bool GenerateThumbnail(string imagePath, string outputPath, int maxSize = 160, bool fitWidth = false)
        {
            if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
                return false;

            try
            {
                using var image = SixLabors.ImageSharp.Image.Load(imagePath);
                return GenerateThumbnailInternal(image, outputPath, maxSize, fitWidth);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 从已加载的 Image 对象生成缩略图并保存到指定路径（PNG 格式）。
        /// 缩略图的最大尺寸（宽或高）不超过 maxSize，并按原始比例缩放。
        /// </summary>
        /// <param name="image">源 Image 对象</param>
        /// <param name="outputPath">缩略图输出文件路径</param>
        /// <param name="maxSize">最大尺寸（宽或高），默认 160</param>
        /// <returns>是否生成成功</returns>
        public bool GenerateThumbnail(SixLabors.ImageSharp.Image image, string outputPath, int maxSize = 160, bool fitWidth = false)
        {
            if (image == null)
                return false;

            try
            {
                return GenerateThumbnailInternal(image, outputPath, maxSize, fitWidth);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 异步生成缩略图并保存到指定路径（PNG 格式）。
        /// </summary>
        /// <param name="imagePath">源图片文件路径</param>
        /// <param name="outputPath">缩略图输出文件路径</param>
        /// <param name="maxSize">最大尺寸（宽或高），默认 160</param>
        /// <returns>是否生成成功</returns>
        public async Task<bool> GenerateThumbnailAsync(string imagePath, string outputPath, int maxSize = 160, bool fitWidth = false)
        {
            if (string.IsNullOrEmpty(imagePath) || !File.Exists(imagePath))
                return false;

            try
            {
                using var image = await SixLabors.ImageSharp.Image.LoadAsync(imagePath);
                return GenerateThumbnailInternal(image, outputPath, maxSize, fitWidth);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 缩略图生成核心逻辑：按比例缩放，使最大边不超过 maxSize，保存为 PNG
        /// </summary>
        private static bool GenerateThumbnailInternal(SixLabors.ImageSharp.Image image, string outputPath, int maxSize, bool fitWidth)
        {
            int srcWidth = image.Width;
            int srcHeight = image.Height;

            if (srcWidth <= 0 || srcHeight <= 0)
                return false;

            if (srcWidth <= maxSize && srcHeight <= maxSize)
            {
                image.Save(outputPath, new PngEncoder());
                return true;
            }

            // 计算缩放比例，使最大边不超过 maxSize
            double ratio = fitWidth ? (double)maxSize / srcWidth : Math.Min((double)maxSize / srcWidth, (double)maxSize / srcHeight);

            // 如果图片本身已经小于等于 maxSize，则不放大
            if (ratio >= 1.0)
            {
                ratio = 1.0;
            }

            int newWidth = fitWidth ? maxSize : (int)Math.Round(srcWidth * ratio);
            int newHeight = (int)Math.Round(srcHeight * ratio);

            // 确保至少 1 像素
            newWidth = Math.Max(1, newWidth);
            newHeight = Math.Max(1, newHeight);

            using var thumbnail = image.Clone(ctx =>
            {
                ctx.Resize(newWidth, newHeight);
            });

            thumbnail.Save(outputPath, new PngEncoder());
            return true;
        }

        #endregion

        /// <summary>
        /// 释放人脸识别资源。
        /// </summary>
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
