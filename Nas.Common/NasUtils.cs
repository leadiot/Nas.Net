namespace Com.Scm.Nas
{
    public class NasUtils
    {
        /// <summary>
        /// 获取上级目录
        /// </summary>
        /// <param name="file">虚拟绝对路径</param>
        /// <returns></returns>
        public static string GetParentPath(string file)
        {
            file = file.TrimEnd(NasEnv.WebSeparator);
            var idx = file.LastIndexOf(NasEnv.WebSeparator);
            if (idx > 0)
            {
                return file.Substring(0, idx);
            }

            return "";
        }

        public static string CombinePath(string path, params string[] names)
        {
            if (names == null || names.Length == 0)
            {
                return path;
            }

            if (string.IsNullOrEmpty(path))
            {
                path = "";
            }

            foreach (var name in names)
            {
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                path += NasEnv.WebSeparator + name;
            }

            return path;
        }

        /// <summary>
        /// 计算图片宽高比（通过最大公约数化简）
        /// </summary>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <returns>化简后的宽高比对象</returns>
        public static NasImageRatio GetAspectRatio(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return new NasImageRatio(0, 0);
            }

            int gcd = Gcd(width, height);
            return new NasImageRatio(width / gcd, height / gcd);
        }

        /// <summary>
        /// 求最大公约数（辗转相除法）
        /// </summary>
        private static int Gcd(int a, int b)
        {
            while (b != 0)
            {
                (a, b) = (b, a % b);
            }
            return a;
        }

        public static NasImageRatioEnums GetAspectRatioEnum(int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return NasImageRatioEnums.None;
            }

            var ratio = (double)width / height;
            return ratio switch
            {
                > 3.0 => NasImageRatioEnums.OverWidth,
                > 1.5 and <= 3.0 => NasImageRatioEnums.NormalWidth,
                > 0.66 and <= 1.5 => NasImageRatioEnums.Squared,
                > 0.33 and <= 0.66 => NasImageRatioEnums.NormalHeight,
                < 0.33 => NasImageRatioEnums.OverHeight,
                _ => NasImageRatioEnums.Other,
            };
        }
    }
}
