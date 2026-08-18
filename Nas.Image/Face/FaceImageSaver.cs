using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Com.Scm.Nas.Face
{
    /// <summary>
    /// 人脸图片裁剪保存器，负责从原图中裁剪人脸区域并保存为独立图片。
    /// 不依赖人脸检测逻辑，仅根据传入的边界框进行裁剪。
    /// </summary>
    public class FaceImageSaver
    {
        /// <summary>
        /// 默认裁剪区域向外扩大比例（0.2 = 20%）
        /// </summary>
        public float ExpandRatio { get; set; } = 0.2f;

        /// <summary>
        /// 输出图片尺寸（0 表示不缩放，保持原始裁剪尺寸）
        /// </summary>
        public int OutputSize { get; set; } = 160;

        /// <summary>
        /// JPEG 保存质量（1-100）
        /// </summary>
        public int JpegQuality { get; set; } = 90;

        /// <summary>
        /// 从原图中裁剪指定人脸区域并保存
        /// </summary>
        /// <param name="imagePath">原图路径</param>
        /// <param name="box">人脸边界框（像素坐标）</param>
        /// <param name="outputPath">输出文件路径</param>
        /// <returns>是否保存成功</returns>
        public async Task<bool> SaveAsync(string imagePath, RectangleF box, string outputPath)
        {
            try
            {
                using var image = await SixLabors.ImageSharp.Image.LoadAsync<Rgba32>(imagePath);
                return SaveInternal(image, box, outputPath);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 从已加载的图片中裁剪指定人脸区域并保存
        /// </summary>
        /// <param name="image">原图</param>
        /// <param name="box">人脸边界框（像素坐标）</param>
        /// <param name="outputPath">输出文件路径</param>
        /// <returns>是否保存成功</returns>
        public bool Save(Image<Rgba32> image, RectangleF box, string outputPath)
        {
            try
            {
                return SaveInternal(image, box, outputPath);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 批量裁剪并保存人脸图片
        /// </summary>
        /// <param name="imagePath">原图路径</param>
        /// <param name="boxes">人脸边界框列表</param>
        /// <param name="outputDirectory">输出目录</param>
        /// <param name="baseFileName">文件名前缀（不含扩展名）</param>
        /// <returns>已保存的文件路径列表</returns>
        public async Task<List<string>> SaveBatchAsync(string imagePath, List<RectangleF> boxes, string outputDirectory, string baseFileName)
        {
            var result = new List<string>();
            if (boxes == null || boxes.Count == 0) return result;

            Directory.CreateDirectory(outputDirectory);
            using var image = await SixLabors.ImageSharp.Image.LoadAsync<Rgba32>(imagePath);

            for (int i = 0; i < boxes.Count; i++)
            {
                var outputPath = Path.Combine(outputDirectory, $"{baseFileName}_{i + 1}.jpg");
                if (SaveInternal(image, boxes[i], outputPath))
                {
                    result.Add(outputPath);
                }
            }

            return result;
        }

        private bool SaveInternal(Image<Rgba32> image, RectangleF box, string outputPath)
        {
            var cropRect = ExpandBox(box, ExpandRatio);

            // 限制裁剪区域在图片范围内
            cropRect.X = Math.Max(0, cropRect.X);
            cropRect.Y = Math.Max(0, cropRect.Y);
            cropRect.Width = Math.Min(image.Width - cropRect.X, cropRect.Width);
            cropRect.Height = Math.Min(image.Height - cropRect.Y, cropRect.Height);

            if (cropRect.Width <= 0 || cropRect.Height <= 0)
                return false;

            // 确保输出目录存在
            var dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using var cloned = image.Clone();
            cloned.Mutate(ctx =>
            {
                ctx.Crop(new Rectangle(
                    (int)cropRect.X, (int)cropRect.Y,
                    (int)cropRect.Width, (int)cropRect.Height));

                if (OutputSize > 0)
                {
                    ctx.Resize(OutputSize, OutputSize);
                }
            });

            cloned.Save(outputPath, new JpegEncoder { Quality = JpegQuality });
            return true;
        }

        /// <summary>
        /// 按比例扩大边界框，保留更多面部上下文
        /// </summary>
        private static RectangleF ExpandBox(RectangleF box, float ratio)
        {
            if (ratio <= 0) return box;

            float expandW = box.Width * ratio;
            float expandH = box.Height * ratio;

            return new RectangleF(
                box.X - expandW * 0.5f,
                box.Y - expandH * 0.5f,
                box.Width + expandW,
                box.Height + expandH);
        }
    }
}
