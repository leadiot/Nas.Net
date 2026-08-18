namespace Com.Scm.Nas.Doc.ImageAnalysis
{
    /// <summary>
    /// 图片分析配置
    /// </summary>
    public class ImageAnalysisConfig
    {
        /// <summary>
        /// 最大并发数
        /// </summary>
        public int MaxConcurrency { get; set; }

        /// <summary>
        /// 队列最大容量
        /// </summary>
        public int QueueCapacity { get; set; } = 500;
    }
}
