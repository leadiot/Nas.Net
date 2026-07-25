using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Com.Scm.Nas.Color
{
    public static class ColorAnalyzer
    {
        public static List<ColorResult> GetTopColors(string imagePath, int count = 10, int quantizationLevel = 32)
        {
            using var image = SixLabors.ImageSharp.Image.Load<Rgb24>(imagePath);
            return GetTopColors(image, count, quantizationLevel);
        }

        public static List<ColorResult> GetTopColors(Image<Rgb24> image, int count = 10, int quantizationLevel = 32)
        {
            var options = new ColorAnalysisOptions
            {
                Count = count,
                QuantizationLevel = quantizationLevel
            };
            return GetTopColors(image, options);
        }

        public static List<ColorResult> GetTopColors(string imagePath, ColorAnalysisOptions options)
        {
            var image = SixLabors.ImageSharp.Image.Load(imagePath);
            
            try
            {
                if (options.EnableMemoryOptimization && (image.Width > options.MaxWidth || image.Height > options.MaxHeight))
                {
                    float scale = System.Math.Min(
                        (float)options.MaxWidth / image.Width,
                        (float)options.MaxHeight / image.Height);

                    if (image.PixelType.BitsPerPixel == 32)
                    {
                        using var rgbaImage = image.CloneAs<Rgba32>();
                        using var scaledImage = ResizeImage(rgbaImage, (int)(image.Width * scale), (int)(image.Height * scale));
                        return GetTopColors(scaledImage, options);
                    }
                    else
                    {
                        using var rgbImage = image.CloneAs<Rgb24>();
                        using var scaledImage = ResizeImage(rgbImage, (int)(image.Width * scale), (int)(image.Height * scale));
                        return GetTopColors(scaledImage, options);
                    }
                }

                if (image.PixelType.BitsPerPixel == 32)
                {
                    using var rgbaImage = image.CloneAs<Rgba32>();
                    if (options.EnableMemoryOptimization && IsLargeImage(rgbaImage))
                    {
                        return GetTopColorsWithTiling(rgbaImage, options);
                    }
                    return GetTopColors(rgbaImage, options);
                }
                else
                {
                    using var rgbImage = image.CloneAs<Rgb24>();
                    if (options.EnableMemoryOptimization && IsLargeImage(rgbImage))
                    {
                        return GetTopColorsWithTiling(rgbImage, options);
                    }
                    return GetTopColors(rgbImage, options);
                }
            }
            finally
            {
                image.Dispose();
            }
        }

        private static bool IsLargeImage(SixLabors.ImageSharp.Image image)
        {
            return image.Width * image.Height > 4096 * 4096;
        }

        private static Image<T> ResizeImage<T>(Image<T> image, int width, int height) where T : unmanaged, IPixel<T>
        {
            return image.Clone(ctx => ctx.Resize(width, height));
        }

        public static List<ColorResult> GetTopColors(Image<Rgb24> image, ColorAnalysisOptions options)
        {
            var colorCounts = new Dictionary<int, int>();
            int totalPixelCount = ProcessImage(image, options, colorCounts);
            return ProcessResults(colorCounts, totalPixelCount, options);
        }

        public static List<ColorResult> GetTopColors(Image<Rgba32> image, ColorAnalysisOptions options)
        {
            var colorCounts = new Dictionary<int, int>();
            int totalPixelCount = ProcessImage(image, options, colorCounts);
            return ProcessResults(colorCounts, totalPixelCount, options);
        }

        private static int ProcessImage(Image<Rgb24> image, ColorAnalysisOptions options, Dictionary<int, int> colorCounts)
        {
            int step = options.SamplingStep > 0 
                ? options.SamplingStep 
                : System.Math.Max(1, (int)System.Math.Sqrt(image.Width * image.Height) / 100);

            int totalPixelCount = 0;

            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < image.Height; y += step)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < image.Width; x += step)
                    {
                        var pixel = row[x];
                        byte r = pixel.R;
                        byte g = pixel.G;
                        byte b = pixel.B;

                        if (ProcessPixelFilters(r, g, b, options))
                            continue;

                        int key = QuantizeColor(r, g, b, options.QuantizationLevel);

                        if (colorCounts.ContainsKey(key))
                            colorCounts[key]++;
                        else
                            colorCounts[key] = 1;

                        totalPixelCount++;
                    }
                }
            });

            return totalPixelCount;
        }

        private static int ProcessImage(Image<Rgba32> image, ColorAnalysisOptions options, Dictionary<int, int> colorCounts)
        {
            int step = options.SamplingStep > 0 
                ? options.SamplingStep 
                : System.Math.Max(1, (int)System.Math.Sqrt(image.Width * image.Height) / 100);

            int totalPixelCount = 0;

            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < image.Height; y += step)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < image.Width; x += step)
                    {
                        var pixel = row[x];

                        if (options.IgnoreTransparentPixels && pixel.A < options.MinAlpha)
                            continue;

                        byte r = pixel.R;
                        byte g = pixel.G;
                        byte b = pixel.B;

                        if (options.ApplyAlphaBlending && pixel.A < 255)
                        {
                            float alpha = pixel.A / 255f;
                            r = (byte)(r * alpha + options.BackgroundR * (1 - alpha));
                            g = (byte)(g * alpha + options.BackgroundG * (1 - alpha));
                            b = (byte)(b * alpha + options.BackgroundB * (1 - alpha));
                        }

                        if (ProcessPixelFilters(r, g, b, options))
                            continue;

                        int key = QuantizeColor(r, g, b, options.QuantizationLevel);

                        if (colorCounts.ContainsKey(key))
                            colorCounts[key]++;
                        else
                            colorCounts[key] = 1;

                        totalPixelCount++;
                    }
                }
            });

            return totalPixelCount;
        }

        private static List<ColorResult> GetTopColorsWithTiling(Image<Rgb24> image, ColorAnalysisOptions options)
        {
            var globalColorCounts = new Dictionary<int, long>();
            long totalPixelCount = 0;

            int tileSize = options.TileSize;
            int tilesX = (image.Width + tileSize - 1) / tileSize;
            int tilesY = (image.Height + tileSize - 1) / tileSize;

            for (int ty = 0; ty < tilesY; ty++)
            {
                for (int tx = 0; tx < tilesX; tx++)
                {
                    int x = tx * tileSize;
                    int y = ty * tileSize;
                    int width = System.Math.Min(tileSize, image.Width - x);
                    int height = System.Math.Min(tileSize, image.Height - y);

                    using var tile = image.Clone(ctx => ctx.Crop(new Rectangle(x, y, width, height)));
                    
                    var tileColorCounts = new Dictionary<int, int>();
                    int tilePixelCount = ProcessImage(tile, options, tileColorCounts);

                    foreach (var kv in tileColorCounts)
                    {
                        if (globalColorCounts.ContainsKey(kv.Key))
                            globalColorCounts[kv.Key] += kv.Value;
                        else
                            globalColorCounts[kv.Key] = kv.Value;
                    }

                    totalPixelCount += tilePixelCount;
                }
            }

            return ProcessResults(globalColorCounts, totalPixelCount, options);
        }

        private static List<ColorResult> GetTopColorsWithTiling(Image<Rgba32> image, ColorAnalysisOptions options)
        {
            var globalColorCounts = new Dictionary<int, long>();
            long totalPixelCount = 0;

            int tileSize = options.TileSize;
            int tilesX = (image.Width + tileSize - 1) / tileSize;
            int tilesY = (image.Height + tileSize - 1) / tileSize;

            for (int ty = 0; ty < tilesY; ty++)
            {
                for (int tx = 0; tx < tilesX; tx++)
                {
                    int x = tx * tileSize;
                    int y = ty * tileSize;
                    int width = System.Math.Min(tileSize, image.Width - x);
                    int height = System.Math.Min(tileSize, image.Height - y);

                    using var tile = image.Clone(ctx => ctx.Crop(new Rectangle(x, y, width, height)));
                    
                    var tileColorCounts = new Dictionary<int, int>();
                    int tilePixelCount = ProcessImage(tile, options, tileColorCounts);

                    foreach (var kv in tileColorCounts)
                    {
                        if (globalColorCounts.ContainsKey(kv.Key))
                            globalColorCounts[kv.Key] += kv.Value;
                        else
                            globalColorCounts[kv.Key] = kv.Value;
                    }

                    totalPixelCount += tilePixelCount;
                }
            }

            return ProcessResults(globalColorCounts, totalPixelCount, options);
        }

        private static bool ProcessPixelFilters(byte r, byte g, byte b, ColorAnalysisOptions options)
        {
            if (!options.IgnoreLowSaturation && !options.IgnoreExtremeBrightness)
                return false;

            float rf = r / 255f;
            float gf = g / 255f;
            float bf = b / 255f;

            float max = System.Math.Max(System.Math.Max(rf, gf), bf);
            float min = System.Math.Min(System.Math.Min(rf, gf), bf);
            float delta = max - min;
            float l = (max + min) / 2;
            float s = delta == 0 ? 0 : (l > 0.5f ? delta / (2 - max - min) : delta / (max + min));

            if (options.IgnoreLowSaturation && s < options.MinSaturation)
                return true;
            if (options.IgnoreExtremeBrightness && (l < options.MinBrightness || l > options.MaxBrightness))
                return true;

            return false;
        }

        private static List<ColorResult> ProcessResults(Dictionary<int, int> colorCounts, int totalPixelCount, ColorAnalysisOptions options)
        {
            if (totalPixelCount == 0)
                return new List<ColorResult>();

            return ProcessResultsInternal(colorCounts.Select(kv => (kv.Key, Count: (long)kv.Value)), totalPixelCount, options);
        }

        private static List<ColorResult> ProcessResults(Dictionary<int, long> colorCounts, long totalPixelCount, ColorAnalysisOptions options)
        {
            if (totalPixelCount == 0)
                return new List<ColorResult>();

            return ProcessResultsInternal(colorCounts.Select(kv => (kv.Key, kv.Value)), totalPixelCount, options);
        }

        private static List<ColorResult> ProcessResultsInternal(IEnumerable<(int Key, long Count)> colorCounts, long totalPixelCount, ColorAnalysisOptions options)
        {
            var results = colorCounts
                .Select(kv => new ColorResult
                {
                    R = (byte)((kv.Key >> 16) & 0xFF),
                    G = (byte)((kv.Key >> 8) & 0xFF),
                    B = (byte)(kv.Key & 0xFF),
                    Percentage = (float)kv.Count / totalPixelCount * 100
                })
                .Where(c => c.Percentage >= options.MinPercentage)
                .OrderByDescending(c => c.Percentage)
                .ToList();

            if (options.ColorMergeThreshold > 0)
            {
                results = MergeSimilarColors(results, options.ColorMergeThreshold);
            }

            if (options.KMeansClusters > 0)
            {
                results = KMeansClustering(results, options.KMeansClusters);
            }

            return results.OrderByDescending(c => c.Percentage)
                          .Take(options.Count)
                          .ToList();
        }

        private static int QuantizeColor(byte r, byte g, byte b, int level)
        {
            int step = 256 / level;

            int rq = (r / step) * step + step / 2;
            int gq = (g / step) * step + step / 2;
            int bq = (b / step) * step + step / 2;

            if (rq > 255) rq = 255;
            if (gq > 255) gq = 255;
            if (bq > 255) bq = 255;

            return (rq << 16) | (gq << 8) | bq;
        }

        private static List<ColorResult> MergeSimilarColors(List<ColorResult> colors, float threshold)
        {
            if (colors.Count == 0) return colors;

            var merged = new List<ColorResult>();
            var used = new bool[colors.Count];

            for (int i = 0; i < colors.Count; i++)
            {
                if (used[i]) continue;

                var current = colors[i];
                float totalR = current.R * current.Percentage;
                float totalG = current.G * current.Percentage;
                float totalB = current.B * current.Percentage;
                float totalPercentage = current.Percentage;

                used[i] = true;

                for (int j = i + 1; j < colors.Count; j++)
                {
                    if (used[j]) continue;

                    float distance = ColorResult.CalculateLabDistance(current, colors[j]);

                    if (distance < threshold)
                    {
                        totalR += colors[j].R * colors[j].Percentage;
                        totalG += colors[j].G * colors[j].Percentage;
                        totalB += colors[j].B * colors[j].Percentage;
                        totalPercentage += colors[j].Percentage;
                        used[j] = true;
                    }
                }

                merged.Add(new ColorResult
                {
                    R = (byte)(totalR / totalPercentage),
                    G = (byte)(totalG / totalPercentage),
                    B = (byte)(totalB / totalPercentage),
                    Percentage = totalPercentage
                });
            }

            return merged;
        }

        private static List<ColorResult> KMeansClustering(List<ColorResult> colors, int k)
        {
            if (colors.Count <= k) return colors;

            var centers = colors.OrderBy(c => c.Percentage).Take(k).ToList();
            var clusters = new List<List<ColorResult>>(k);

            for (int iter = 0; iter < 10; iter++)
            {
                clusters.Clear();
                for (int i = 0; i < k; i++)
                    clusters.Add(new List<ColorResult>());

                foreach (var color in colors)
                {
                    float minDistance = float.MaxValue;
                    int minIndex = 0;

                    for (int i = 0; i < k; i++)
                    {
                        float distance = ColorResult.CalculateLabDistance(color, centers[i]);
                        if (distance < minDistance)
                        {
                            minDistance = distance;
                            minIndex = i;
                        }
                    }

                    clusters[minIndex].Add(color);
                }

                bool changed = false;
                for (int i = 0; i < k; i++)
                {
                    if (clusters[i].Count == 0) continue;

                    float totalR = 0, totalG = 0, totalB = 0, totalPercentage = 0;
                    foreach (var c in clusters[i])
                    {
                        totalR += c.R * c.Percentage;
                        totalG += c.G * c.Percentage;
                        totalB += c.B * c.Percentage;
                        totalPercentage += c.Percentage;
                    }

                    var newCenter = new ColorResult
                    {
                        R = (byte)(totalR / totalPercentage),
                        G = (byte)(totalG / totalPercentage),
                        B = (byte)(totalB / totalPercentage),
                        Percentage = totalPercentage
                    };

                    if (ColorResult.CalculateLabDistance(centers[i], newCenter) > 1)
                    {
                        centers[i] = newCenter;
                        changed = true;
                    }
                }

                if (!changed) break;
            }

            return centers;
        }
    }
}