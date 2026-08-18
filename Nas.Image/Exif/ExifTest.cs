using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;

namespace Com.Scm.Nas.Exif
{
    public static class ExifTest
    {
        public static void GenerateGpsTestImages(string outputDir = "TestImages")
        {
            Directory.CreateDirectory(outputDir);

            var beijingImage = CreateImageWithGps(
                "beijing.jpg",
                39.9042, 116.4074,
                "北京天安门广场",
                outputDir
            );

            var shanghaiImage = CreateImageWithGps(
                "shanghai.jpg",
                31.2304, 121.4737,
                "上海外滩",
                outputDir
            );

            var guangzhouImage = CreateImageWithGps(
                "guangzhou.jpg",
                23.1291, 113.2644,
                "广州塔",
                outputDir
            );

            Console.WriteLine($"GPS测试图片已生成到: {Path.GetFullPath(outputDir)}");
            Console.WriteLine($"  - beijing.jpg (北京天安门广场: 39.9042°N, 116.4074°E)");
            Console.WriteLine($"  - shanghai.jpg (上海外滩: 31.2304°N, 121.4737°E)");
            Console.WriteLine($"  - guangzhou.jpg (广州塔: 23.1291°N, 113.2644°E)");
        }

        private static Image<Rgba32> CreateImageWithGps(string fileName, double latitude, double longitude, string locationName, string outputDir)
        {
            var image = new Image<Rgba32>(400, 300);

            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < image.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < image.Width; x++)
                    {
                        float t = (float)y / image.Height;
                        byte r = (byte)(100 + t * 155);
                        byte g = (byte)(120 + t * 100);
                        byte b = (byte)(140 + t * 80);
                        row[x] = new Rgba32(r, g, b);
                    }
                }
            });

            var profile = new ExifProfile();

            profile.SetValue(ExifTag.Make, "TestCamera");
            profile.SetValue(ExifTag.Model, "MockCamera-X1");
            profile.SetValue(ExifTag.DateTimeOriginal, DateTime.Now.ToString("yyyy:MM:dd HH:mm:ss"));
            profile.SetValue(ExifTag.Software, "Nas.Image Test");

            var latRef = latitude >= 0 ? "N" : "S";
            var lngRef = longitude >= 0 ? "E" : "W";

            profile.SetValue(ExifTag.GPSLatitudeRef, latRef);
            profile.SetValue(ExifTag.GPSLongitudeRef, lngRef);
            profile.SetValue(ExifTag.GPSAltitudeRef, (byte)0);

            var latParts = ConvertDegreesToRationalArray(Math.Abs(latitude));
            var lngParts = ConvertDegreesToRationalArray(Math.Abs(longitude));

            profile.SetValue(ExifTag.GPSLatitude, latParts);
            profile.SetValue(ExifTag.GPSLongitude, lngParts);
            profile.SetValue(ExifTag.GPSAltitude, new Rational(45, 1));

            image.Metadata.ExifProfile = profile;

            string outputPath = Path.Combine(outputDir, fileName);
            image.SaveAsJpeg(outputPath);

            return image;
        }

        private static Rational[] ConvertDegreesToRationalArray(double degrees)
        {
            int d = (int)degrees;
            double remainder = degrees - d;
            int m = (int)(remainder * 60);
            double s = (remainder * 60 - m) * 60;

            return new[]
            {
                new Rational((uint)d, 1U),
                new Rational((uint)m, 1U),
                new Rational((uint)(s * 10000), 10000U)
            };
        }

        public static void VerifyGpsImages(string testDir = "TestImages")
        {
            if (!Directory.Exists(testDir))
            {
                Console.WriteLine($"测试目录不存在: {testDir}");
                return;
            }

            var files = Directory.GetFiles(testDir, "*.jpg");
            foreach (var file in files)
            {
                try
                {
                    var exif = ExifReader.ReadExif(file);
                    Console.WriteLine($"\n{Path.GetFileName(file)}:");

                    if (!string.IsNullOrEmpty(exif.Make))
                        Console.WriteLine($"  相机: {exif.Make} {exif.Model}");

                    if (exif.Gps != null && exif.Gps.Latitude.HasValue)
                    {
                        Console.WriteLine($"  GPS坐标: {exif.Gps.Latitude:F6}°{exif.Gps.LatitudeRef}, {exif.Gps.Longitude:F6}°{exif.Gps.LongitudeRef}");
                        if (exif.Gps.Altitude.HasValue)
                            Console.WriteLine($"  海拔: {exif.Gps.Altitude:F1}米");
                    }
                    else
                    {
                        Console.WriteLine($"  GPS信息: 无");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"{Path.GetFileName(file)}: 读取失败 - {ex.Message}");
                }
            }
        }
    }
}