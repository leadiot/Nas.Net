namespace Com.Scm.Nas.Color
{
    /// <summary>
    /// 颜色分析选项配置类
    /// </summary>
    public class ColorAnalysisOptions
    {
        /// <summary>
        /// 返回的主要颜色数量（默认10）
        /// </summary>
        public int Count { get; set; } = 10;

        /// <summary>
        /// 颜色量化级别，将RGB各通道分成多少个区间（默认32）
        /// 级别越高，颜色区分越细，但计算量越大
        /// 推荐值：16-32（快速），64-128（高精度）
        /// </summary>
        public int QuantizationLevel { get; set; } = 32;

        /// <summary>
        /// 采样步长，每隔多少像素采样一次（默认0，自动计算）
        /// 值为0时，根据图像大小自动计算：sqrt(width * height) / 100
        /// 值为1时，全像素采样（精度最高，速度最慢）
        /// 值大于1时，按步长跳采样（速度快，精度略有损失）
        /// </summary>
        public int SamplingStep { get; set; } = 0;

        /// <summary>
        /// 最小百分比阈值，低于此百分比的颜色将被过滤（默认0，不过滤）
        /// 例如设置为0.5，则只保留占比超过0.5%的颜色
        /// 用于过滤噪点颜色
        /// </summary>
        public float MinPercentage { get; set; } = 0f;

        /// <summary>
        /// 颜色合并阈值（基于CIE Lab色差空间），默认0（不合并）
        /// 当两个颜色的Lab距离小于此值时，会被合并为一个颜色
        /// 推荐值：10-20（合并视觉相似颜色），30-50（合并差异较大的颜色）
        /// 人眼通常难以区分Lab距离小于10的颜色
        /// </summary>
        public float ColorMergeThreshold { get; set; } = 0f;

        /// <summary>
        /// K-Means聚类数量，默认0（不启用）
        /// 当图像颜色非常复杂且难以手动调参时，可启用此选项
        /// 强制将颜色聚为指定数量的类别
        /// </summary>
        public int KMeansClusters { get; set; } = 0;

        /// <summary>
        /// 是否忽略低饱和度颜色（灰色），默认false
        /// 启用后，饱和度低于MinSaturation的颜色将被跳过
        /// </summary>
        public bool IgnoreLowSaturation { get; set; } = false;

        /// <summary>
        /// 最小饱和度阈值，默认0.1
        /// 当IgnoreLowSaturation为true时，低于此值的颜色被视为灰色并跳过
        /// 范围：0-1
        /// </summary>
        public float MinSaturation { get; set; } = 0.1f;

        /// <summary>
        /// 是否忽略极端亮度颜色（接近纯黑或纯白），默认false
        /// 启用后，亮度超出[MinBrightness, MaxBrightness]范围的颜色将被跳过
        /// </summary>
        public bool IgnoreExtremeBrightness { get; set; } = false;

        /// <summary>
        /// 最小亮度阈值，默认0.05（5%）
        /// 当IgnoreExtremeBrightness为true时，低于此值的颜色被视为接近黑色并跳过
        /// 范围：0-1
        /// </summary>
        public float MinBrightness { get; set; } = 0.05f;

        /// <summary>
        /// 最大亮度阈值，默认0.95（95%）
        /// 当IgnoreExtremeBrightness为true时，高于此值的颜色被视为接近白色并跳过
        /// 范围：0-1
        /// </summary>
        public float MaxBrightness { get; set; } = 0.95f;

        /// <summary>
        /// 是否忽略透明像素，默认true
        /// 启用后，Alpha值低于MinAlpha的像素将被跳过
        /// 仅适用于带有Alpha通道的图像（如PNG）
        /// </summary>
        public bool IgnoreTransparentPixels { get; set; } = true;

        /// <summary>
        /// 最小Alpha阈值，默认128（半透明）
        /// 当IgnoreTransparentPixels为true时，Alpha值低于此值的像素被视为透明并跳过
        /// 范围：0-255
        /// </summary>
        public float MinAlpha { get; set; } = 128f;

        /// <summary>
        /// 是否应用Alpha混合，默认false
        /// 启用后，半透明像素的RGB值将与背景色混合计算
        /// 计算公式：最终颜色 = 前景色 × alpha + 背景色 × (1 - alpha)
        /// </summary>
        public bool ApplyAlphaBlending { get; set; } = false;

        /// <summary>
        /// Alpha混合时的背景色红色通道，默认255（白色）
        /// </summary>
        public byte BackgroundR { get; set; } = 255;

        /// <summary>
        /// Alpha混合时的背景色绿色通道，默认255（白色）
        /// </summary>
        public byte BackgroundG { get; set; } = 255;

        /// <summary>
        /// Alpha混合时的背景色蓝色通道，默认255（白色）
        /// </summary>
        public byte BackgroundB { get; set; } = 255;

        /// <summary>
        /// 最大宽度限制，默认2048
        /// 当EnableMemoryOptimization为true且图像宽度超过此值时，自动缩放图像
        /// 用于处理超大图像时控制内存占用
        /// </summary>
        public int MaxWidth { get; set; } = 2048;

        /// <summary>
        /// 最大高度限制，默认2048
        /// 当EnableMemoryOptimization为true且图像高度超过此值时，自动缩放图像
        /// 用于处理超大图像时控制内存占用
        /// </summary>
        public int MaxHeight { get; set; } = 2048;

        /// <summary>
        /// 是否启用内存优化，默认true
        /// 启用后会对超大图像进行自动缩放和分块处理
        /// 建议在处理4K及以上分辨率图像时保持启用
        /// </summary>
        public bool EnableMemoryOptimization { get; set; } = true;

        /// <summary>
        /// 分块处理的块大小，默认512
        /// 当图像超过4K×4K时，自动采用分块处理
        /// 每个块单独处理，处理完后立即释放，颜色统计结果累加
        /// 较小的值占用内存更少，但处理速度较慢
        /// 推荐值：256（低内存），512（平衡），1024（高速）
        /// </summary>
        public int TileSize { get; set; } = 512;
    }
}