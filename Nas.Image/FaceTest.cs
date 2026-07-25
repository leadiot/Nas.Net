using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace Com.Scm.Nas.Image
{
    public static class FaceTest
    {
        public static Image<Rgb24> GenerateTestFaceImage(int width = 112, int height = 112)
        {
            var image = new Image<Rgb24>(width, height);
            
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < width; x++)
                    {
                        float cx = width / 2f;
                        float cy = height / 2f;
                        float dist = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        
                        if (dist < width * 0.35f)
                        {
                            float brightness = 0.7f + 0.3f * (float)Math.Cos(dist / (width * 0.35f) * Math.PI);
                            row[x] = new Rgb24(
                                (byte)(240 * brightness),
                                (byte)(200 * brightness),
                                (byte)(180 * brightness)
                            );
                        }
                        else if (dist < width * 0.45f)
                        {
                            row[x] = new Rgb24(100, 80, 70);
                        }
                        else
                        {
                            row[x] = new Rgb24(40, 40, 40);
                        }
                    }
                }
            });
            
            return image;
        }

        public static Image<Rgb24> GenerateTestMultiFaceImage(int width = 640, int height = 480)
        {
            var image = new Image<Rgb24>(width, height);
            
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < width; x++)
                    {
                        row[x] = new Rgb24(30, 30, 40);
                    }
                }
            });

            DrawFaceCircle(image, width * 0.3f, height * 0.35f, 60);
            DrawFaceCircle(image, width * 0.7f, height * 0.35f, 50);
            DrawFaceCircle(image, width * 0.5f, height * 0.7f, 70);

            return image;
        }

        private static void DrawFaceCircle(Image<Rgb24> image, float cx, float cy, float radius)
        {
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < image.Height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < image.Width; x++)
                    {
                        float dist = (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                        
                        if (dist < radius)
                        {
                            float brightness = 0.7f + 0.3f * (float)Math.Cos(dist / radius * Math.PI);
                            row[x] = new Rgb24(
                                (byte)(240 * brightness),
                                (byte)(200 * brightness),
                                (byte)(180 * brightness)
                            );
                        }
                        else if (dist < radius * 1.15f)
                        {
                            row[x] = new Rgb24(100, 80, 70);
                        }
                    }
                }
            });
        }

        public static void GenerateTestImages(string outputDir = "TestImages")
        {
            Directory.CreateDirectory(outputDir);

            var face1 = GenerateTestFaceImage();
            face1.Save(Path.Combine(outputDir, "face1.png"));

            var face2 = GenerateTestFaceImage();
            face2.Save(Path.Combine(outputDir, "face2.png"));

            var multiFace = GenerateTestMultiFaceImage();
            multiFace.Save(Path.Combine(outputDir, "multi_face.png"));

            Console.WriteLine($"测试图片已生成到: {Path.GetFullPath(outputDir)}");
        }
    }
}