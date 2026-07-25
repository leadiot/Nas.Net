namespace Com.Scm.Nas.Color
{
    public class ColorResult
    {
        public byte R { get; set; }
        public byte G { get; set; }
        public byte B { get; set; }
        public float Percentage { get; set; }
        public string Hex => $"#{R:X2}{G:X2}{B:X2}";
        public string Name => GetColorName();

        public static float CalculateLabDistance(ColorResult c1, ColorResult c2)
        {
            return CalculateLabDistance(c1.R, c1.G, c1.B, c2.R, c2.G, c2.B);
        }

        public static float CalculateLabDistance(byte r1, byte g1, byte b1, byte r2, byte g2, byte b2)
        {
            float l1, a1, b1_lab, l2, a2, b2_lab;
            RgbToLab(r1, g1, b1, out l1, out a1, out b1_lab);
            RgbToLab(r2, g2, b2, out l2, out a2, out b2_lab);

            float deltaL = l1 - l2;
            float deltaA = a1 - a2;
            float deltaB = b1_lab - b2_lab;

            return (float)System.Math.Sqrt(deltaL * deltaL + deltaA * deltaA + deltaB * deltaB);
        }

        private static void RgbToLab(byte r, byte g, byte b, out float l, out float a, out float b_lab)
        {
            float rf = r / 255f;
            float gf = g / 255f;
            float bf = b / 255f;

            rf = rf > 0.04045f ? (float)System.Math.Pow((rf + 0.055f) / 1.055f, 2.4f) : rf / 12.92f;
            gf = gf > 0.04045f ? (float)System.Math.Pow((gf + 0.055f) / 1.055f, 2.4f) : gf / 12.92f;
            bf = bf > 0.04045f ? (float)System.Math.Pow((bf + 0.055f) / 1.055f, 2.4f) : bf / 12.92f;

            float x = (rf * 0.4124f + gf * 0.3576f + bf * 0.1805f) / 0.95047f;
            float y = (rf * 0.2126f + gf * 0.7152f + bf * 0.0722f) / 1.00000f;
            float z = (rf * 0.0193f + gf * 0.1192f + bf * 0.9505f) / 1.08883f;

            x = x > 0.008856f ? (float)System.Math.Pow(x, 1.0 / 3.0) : (7.787f * x + 16.0f / 116.0f);
            y = y > 0.008856f ? (float)System.Math.Pow(y, 1.0 / 3.0) : (7.787f * y + 16.0f / 116.0f);
            z = z > 0.008856f ? (float)System.Math.Pow(z, 1.0 / 3.0) : (7.787f * z + 16.0f / 116.0f);

            l = 116f * y - 16f;
            a = 500f * (x - y);
            b_lab = 200f * (y - z);
        }

        private string GetColorName()
        {
            var r = R / 255f;
            var g = G / 255f;
            var b = B / 255f;

            float max = System.Math.Max(System.Math.Max(r, g), b);
            float min = System.Math.Min(System.Math.Min(r, g), b);
            float delta = max - min;

            float h = 0, s = 0, l = (max + min) / 2;

            if (delta > 0)
            {
                s = l > 0.5f ? delta / (2 - max - min) : delta / (max + min);

                if (max == r) h = ((g - b) / delta + (g < b ? 6 : 0)) / 6;
                else if (max == g) h = ((b - r) / delta + 2) / 6;
                else h = ((r - g) / delta + 4) / 6;
            }

            h *= 360;

            if (l < 0.1f) return "黑色";
            if (l > 0.9f) return "白色";
            if (s < 0.1f) return "灰色";

            if (h >= 0 && h < 30) return "红色";
            if (h >= 30 && h < 60) return "橙色";
            if (h >= 60 && h < 90) return "黄色";
            if (h >= 90 && h < 120) return "黄绿色";
            if (h >= 120 && h < 150) return "绿色";
            if (h >= 150 && h < 180) return "蓝绿色";
            if (h >= 180 && h < 210) return "青色";
            if (h >= 210 && h < 240) return "天蓝色";
            if (h >= 240 && h < 270) return "蓝色";
            if (h >= 270 && h < 300) return "紫色";
            if (h >= 300 && h < 330) return "品红色";
            if (h >= 330 && h < 360) return "粉红色";

            return "未知";
        }
    }
}
