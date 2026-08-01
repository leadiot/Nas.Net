namespace Com.Scm.Nas.Doc.ImageAnalysis
{
    /// <summary>
    /// 图片分析后台任务队列接口
    /// </summary>
    public interface IImageAnalysisQueue
    {
        /// <summary>
        /// 将图片分析任务入队
        /// </summary>
        ValueTask EnqueueAsync(ImageAnalysisTask task, CancellationToken cancellationToken = default);

        /// <summary>
        /// 尝试入队（不阻塞，队列满时返回false）
        /// </summary>
        bool TryEnqueue(ImageAnalysisTask task);

        /// <summary>
        /// 获取队列中待处理任务数量
        /// </summary>
        int QueuedCount { get; }
    }
}
