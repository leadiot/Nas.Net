using Com.Scm.Config;
using Com.Scm.Utils;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SqlSugar;
using System.Threading.Channels;

namespace Com.Scm.Nas.Image
{
    /// <summary>
    /// 图片分析后台服务
    /// </summary>
    public class ImageAnalysisBackgroundService : BackgroundService, IImageAnalysisQueue
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ISqlSugarClient _sqlClient;
        private readonly EnvConfig _envConfig;
        private readonly Channel<ImageAnalysisTask> _channel;
        private int _queuedCount;
        private int _processingCount;
        private int _maxConcurrency;

        /// <summary>
        /// 获取队列中待处理任务数量
        /// </summary>
        public int QueuedCount => _channel.Reader.Count;

        /// <summary>
        /// 当前正在处理的任务数量
        /// </summary>
        public int ProcessingCount => _processingCount;

        /// <summary>
        /// 最大并发数
        /// </summary>
        public int MaxConcurrency => _maxConcurrency;

        public ImageAnalysisBackgroundService(
            IServiceProvider serviceProvider,
            ISqlSugarClient sqlClient,
            EnvConfig envConfig)
        {
            _serviceProvider = serviceProvider;
            _sqlClient = sqlClient;
            _envConfig = envConfig;

            _maxConcurrency = GetMaxConcurrency();

            var options = new BoundedChannelOptions(500)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false
            };

            _channel = Channel.CreateBounded<ImageAnalysisTask>(options);
        }

        /// <summary>
        /// 将图片分析任务入队
        /// </summary>
        public async ValueTask EnqueueAsync(ImageAnalysisTask task, CancellationToken cancellationToken = default)
        {
            if (task == null || string.IsNullOrEmpty(task.ImagePath))
                return;

            await _channel.Writer.WriteAsync(task, cancellationToken);
            Interlocked.Increment(ref _queuedCount);

            LogUtils.Debug("ImageAnalysis", $"图片分析任务入队: {Path.GetFileName(task.ImagePath)}, " +
                $"队列={_queuedCount}");
        }

        /// <summary>
        /// 尝试入队（不阻塞）
        /// </summary>
        public bool TryEnqueue(ImageAnalysisTask task)
        {
            if (task == null || string.IsNullOrEmpty(task.ImagePath))
                return false;

            if (_channel.Writer.TryWrite(task))
            {
                Interlocked.Increment(ref _queuedCount);
                LogUtils.Debug("ImageAnalysis", $"图片分析任务入队: {Path.GetFileName(task.ImagePath)}");
                return true;
            }

            LogUtils.Debug("ImageAnalysis", $"图片分析队列已满，跳过: {Path.GetFileName(task.ImagePath)}");
            return false;
        }

        /// <summary>
        /// 后台服务主循环
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            LogUtils.Info("ImageAnalysis", "图片分析后台服务启动");

            // 启动时恢复未完成的任务
            await RecoverPendingTasksAsync(stoppingToken);

            var semaphore = new SemaphoreSlim(_maxConcurrency, _maxConcurrency);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var task = await _channel.Reader.ReadAsync(stoppingToken);
                    Interlocked.Decrement(ref _queuedCount);

                    await semaphore.WaitAsync(stoppingToken);
                    _ = ProcessTaskAsync(task, semaphore, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    LogUtils.Error("ImageAnalysis", $"队列读取异常", ex.Message);
                }
            }

            // 优雅关闭：等待正在执行的任务完成
            LogUtils.Info("ImageAnalysis", "图片分析后台服务正在关闭...");
            _channel.Writer.Complete();

            // 等待通道中所有任务处理完成
            try
            {
                while (_channel.Reader.TryRead(out var task))
                {
                    LogUtils.Debug("ImageAnalysis", $"关闭中处理剩余任务: {Path.GetFileName(task.ImagePath)}");
                    await ProcessTaskCoreAsync(task, CancellationToken.None);
                }
            }
            catch { }

            LogUtils.Info("ImageAnalysis", "图片分析后台服务已停止");
        }

        /// <summary>
        /// 处理单个任务（带信号量管理）
        /// </summary>
        private async Task ProcessTaskAsync(ImageAnalysisTask task, SemaphoreSlim semaphore, CancellationToken stoppingToken)
        {
            Interlocked.Increment(ref _processingCount);
            try
            {
                await ProcessTaskCoreAsync(task, stoppingToken);
            }
            catch (Exception ex)
            {
                LogUtils.Error("ImageAnalysis", $"任务处理异常: {task.ImagePath}", ex.Message);
            }
            finally
            {
                Interlocked.Decrement(ref _processingCount);
                semaphore.Release();
            }
        }

        /// <summary>
        /// 任务核心处理逻辑
        /// </summary>
        private async Task ProcessTaskCoreAsync(ImageAnalysisTask task, CancellationToken cancellationToken)
        {
            try
            {
                // 轻量级前置检查
                if (string.IsNullOrEmpty(task.ImagePath) || !File.Exists(task.ImagePath))
                {
                    LogUtils.Debug("ImageAnalysis", $"图片文件不存在，跳过: {task.ImagePath}");
                    return;
                }

                var ext = Path.GetExtension(task.ImagePath).TrimStart('.').ToLower();
                if (!NasHelper.IsImage(ext))
                {
                    LogUtils.Debug("ImageAnalysis", $"非图片文件，跳过: {task.ImagePath}");
                    return;
                }

                // 检查是否已完成（可被跳过）
                var existing = await _sqlClient.Queryable<NasDocImageAnalysisDao>()
                    .Where(a => a.res_id == task.ResId)
                    .FirstAsync();

                if (existing != null && existing.status == AnalysisStatusEnum.Completed)
                {
                    LogUtils.Debug("ImageAnalysis", $"图片已分析过，跳过: {task.ImagePath}");
                    return;
                }

                LogUtils.Info("ImageAnalysis", $"开始分析图片: {Path.GetFileName(task.ImagePath)}, " +
                    $"队列={_queuedCount}, 处理中={_processingCount}");

                cancellationToken.ThrowIfCancellationRequested();

                // 创建作用域获取分析服务
                using var scope = _serviceProvider.CreateScope();
                var analyzer = scope.ServiceProvider.GetRequiredService<ImageAnalysisService>();

                await analyzer.AnalyzeAndStoreAsync(
                    task.ImagePath,
                    task.ResId,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                LogUtils.Debug("ImageAnalysis", $"任务已取消: {task.ImagePath}");
            }
            catch (Exception ex)
            {
                LogUtils.Error("ImageAnalysis", $"任务处理失败: {task.ImagePath}", ex.Message);
            }
        }

        /// <summary>
        /// 启动时恢复数据库中未完成的任务
        /// </summary>
        private async Task RecoverPendingTasksAsync(CancellationToken cancellationToken)
        {
            try
            {
                var pendingList = await _sqlClient.Queryable<NasDocImageAnalysisDao>()
                    .Where(a => a.status == AnalysisStatusEnum.Pending || a.status == AnalysisStatusEnum.Processing)
                    .ToListAsync();

                if (pendingList.Count == 0) return;

                LogUtils.Info("ImageAnalysis", $"发现 {pendingList.Count} 个未完成的分析任务，正在恢复...");

                foreach (var item in pendingList)
                {
                    if (cancellationToken.IsCancellationRequested) break;

                    // 将Processing状态重置为Pending
                    if (item.status == AnalysisStatusEnum.Processing)
                    {
                        item.status = AnalysisStatusEnum.Pending;
                        item.error_message = "服务重启恢复";
                        await _sqlClient.Updateable(item).ExecuteCommandAsync();
                    }

                    if (!string.IsNullOrEmpty(item.path) && File.Exists(item.path))
                    {
                        await EnqueueAsync(new ImageAnalysisTask
                        {
                            ImagePath = item.path,
                            ResId = item.res_id,
                        }, cancellationToken);
                    }
                    else
                    {
                        LogUtils.Debug("ImageAnalysis", $"恢复任务跳过（文件不存在）: {item.path}");
                    }
                }
            }
            catch (Exception ex)
            {
                LogUtils.Error("ImageAnalysis", $"恢复任务异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 获取最大并发数
        /// </summary>
        private int GetMaxConcurrency()
        {
            var config = AppUtils.GetConfig<ImageAnalysisConfig>("ImageAnalysis");
            if (config != null && config.MaxConcurrency > 0)
            {
                return config.MaxConcurrency;
            }

            // 根据CPU核心数动态计算，至少1，最多4
            var cpuCount = Environment.ProcessorCount;
            return Math.Clamp(cpuCount / 2, 1, 4);
        }
    }
}
