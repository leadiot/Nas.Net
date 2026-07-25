using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Com.Scm.Nas.Image
{
    public static class FaceTest
    {
        public static Image<Rgba32> GenerateRealisticFace(int width = 256, int height = 256)
        {
            var image = new Image<Rgba32>(width, height);
            
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < width; x++)
                    {
                        row[x] = new Rgba32(200, 180, 160, 255);
                    }
                }
            });

            float cx = width / 2f;
            float cy = height / 2f;

            DrawEllipse(image, cx, cy, width * 0.35f, height * 0.45f, new Rgba32(255, 230, 200));
            DrawEllipse(image, cx, cy, width * 0.3f, height * 0.38f, new Rgba32(255, 240, 220));
            
            float eyeSize = width * 0.08f;
            float eyeY = cy - height * 0.08f;
            
            DrawEllipse(image, cx - width * 0.15f, eyeY, eyeSize, eyeSize * 0.6f, new Rgba32(255, 255, 255));
            DrawEllipse(image, cx + width * 0.15f, eyeY, eyeSize, eyeSize * 0.6f, new Rgba32(255, 255, 255));
            
            DrawEllipse(image, cx - width * 0.15f, eyeY, eyeSize * 0.5f, eyeSize * 0.35f, new Rgba32(40, 40, 50));
            DrawEllipse(image, cx + width * 0.15f, eyeY, eyeSize * 0.5f, eyeSize * 0.35f, new Rgba32(40, 40, 50));
            
            DrawEllipse(image, cx - width * 0.15f, eyeY - eyeSize * 0.15f, eyeSize * 0.15f, eyeSize * 0.1f, new Rgba32(255, 255, 255));
            DrawEllipse(image, cx + width * 0.15f, eyeY - eyeSize * 0.15f, eyeSize * 0.15f, eyeSize * 0.1f, new Rgba32(255, 255, 255));

            DrawEllipse(image, cx, cy + height * 0.05f, width * 0.08f, height * 0.1f, new Rgba32(220, 150, 140));
            DrawEllipse(image, cx, cy + height * 0.08f, width * 0.05f, height * 0.04f, new Rgba32(180, 100, 100));

            float mouthWidth = width * 0.25f;
            float mouthHeight = height * 0.08f;
            DrawEllipse(image, cx, cy + height * 0.2f, mouthWidth, mouthHeight, new Rgba32(150, 80, 80));
            DrawEllipse(image, cx, cy + height * 0.18f, mouthWidth * 0.8f, mouthHeight * 0.4f, new Rgba32(200, 120, 120));

            DrawEllipse(image, cx - width * 0.18f, cy + height * 0.08f, width * 0.05f, height * 0.04f, new Rgba32(255, 220, 200));
            DrawEllipse(image, cx + width * 0.18f, cy + height * 0.08f, width * 0.05f, height * 0.04f, new Rgba32(255, 220, 200));

            float eyebrowLength = width * 0.18f;
            float eyebrowHeight = height * 0.03f;
            DrawEllipse(image, cx - width * 0.15f, eyeY - height * 0.12f, eyebrowLength, eyebrowHeight, new Rgba32(80, 60, 50));
            DrawEllipse(image, cx + width * 0.15f, eyeY - height * 0.12f, eyebrowLength, eyebrowHeight, new Rgba32(80, 60, 50));

            return image;
        }

        private static void DrawEllipse(Image<Rgba32> image, float cx, float cy, float rx, float ry, Rgba32 color)
        {
            int minX = Math.Max(0, (int)(cx - rx - 1));
            int maxX = Math.Min(image.Width - 1, (int)(cx + rx + 1));
            int minY = Math.Max(0, (int)(cy - ry - 1));
            int maxY = Math.Min(image.Height - 1, (int)(cy + ry + 1));

            image.ProcessPixelRows(accessor =>
            {
                for (int y = minY; y <= maxY; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dx = (x - cx) / rx;
                        float dy = (y - cy) / ry;
                        if (dx * dx + dy * dy <= 1.0f)
                        {
                            row[x] = color;
                        }
                    }
                }
            });
        }

        public static Image<Rgba32> GenerateRealisticMultiFace(int width = 640, int height = 480)
        {
            var image = new Image<Rgba32>(width, height);
            
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < height; y++)
                {
                    var row = accessor.GetRowSpan(y);
                    for (int x = 0; x < width; x++)
                    {
                        row[x] = new Rgba32(100, 120, 140, 255);
                    }
                }
            });

            var face1 = GenerateRealisticFace(160, 160);
            var face2 = GenerateRealisticFace(140, 140);
            var face3 = GenerateRealisticFace(180, 180);

            image.Mutate(ctx =>
            {
                ctx.DrawImage(face1, new Point((int)(width * 0.15), (int)(height * 0.18)), 1f);
                ctx.DrawImage(face2, new Point((int)(width * 0.65), (int)(height * 0.15)), 1f);
                ctx.DrawImage(face3, new Point((int)(width * 0.4), (int)(height * 0.55)), 1f);
            });

            return image;
        }

        public static void GenerateTestImages(string outputDir = "TestImages")
        {
            Directory.CreateDirectory(outputDir);

            var face1 = GenerateRealisticFace();
            face1.Save(Path.Combine(outputDir, "face1.png"));

            var face2 = GenerateRealisticFace();
            face2.Save(Path.Combine(outputDir, "face2.png"));

            var multiFace = GenerateRealisticMultiFace();
            multiFace.Save(Path.Combine(outputDir, "multi_face.png"));

            Console.WriteLine($"测试图片已生成到: {Path.GetFullPath(outputDir)}");
        }
    }
}