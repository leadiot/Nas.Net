using Com.Scm.Config;
using Com.Scm.Enums;
using Com.Scm.Nas.Color;
using Com.Scm.Nas.Config;
using Com.Scm.Nas.Face;
using Com.Scm.Nas.Geo;
using Com.Scm.Nas.Image;
using Com.Scm.Service;
using Com.Scm.Utils;
using SqlSugar;

namespace Com.Scm.Nas.Doc.ImageAnalysis
{
    /// <summary>
    /// 图片分析服务，负责对图片进行人脸检测、颜色分析和EXIF信息提取，并将结果存储到数据库。
    /// </summary>
    public class ImageAnalysisService : AppService
    {
        private readonly EnvConfig _envConfig;
        private readonly FaceRecognizerConfig _frcConfig;
        private readonly ThumbnailConfig _thumbConfig;
        private readonly Lazy<ImageAnalyzer> _analyzer;
        private readonly FaceImageSaver _faceImageSaver;
        private readonly GeocoderService _geocoder;

        /// <summary>
        /// 人脸相似度阈值，高于此值认为是同一个人
        /// </summary>
        private readonly float _similarityThreshold = 0.6f;

        public ImageAnalysisService(
            ISqlSugarClient sqlClient,
            EnvConfig envConfig,
            FaceRecognizerConfig frcConfig,
            ThumbnailConfig thumbConfig,
            GeocoderService geocoder)
        {
            _SqlClient = sqlClient;
            _envConfig = envConfig;
            _frcConfig = frcConfig;
            _thumbConfig = thumbConfig;
            _geocoder = geocoder;

            _faceImageSaver = new FaceImageSaver();
            _faceImageSaver.OutputSize = _frcConfig.OutputSize;
            _faceImageSaver.JpegQuality = _frcConfig.JpegQuality;
            _faceImageSaver.ExpandRatio = _frcConfig.ExpandRatio;

            _analyzer = new Lazy<ImageAnalyzer>(() =>
            {
                var modelDir = _envConfig.GetDataPath("models");
                var ultraFaceModelPath = Path.Combine(modelDir, "version-RFB-640.onnx");
                var arcFaceModelPath = Path.Combine(modelDir, "arcfaceresnet100-11-int8.onnx");

                if (!File.Exists(ultraFaceModelPath) || !File.Exists(arcFaceModelPath))
                {
                    LogUtils.Debug("ImageAnalysis", "人脸识别模型文件不存在，将只进行颜色分析和EXIF读取");
                    return new ImageAnalyzer(frcConfig);
                }

                return new ImageAnalyzer(ultraFaceModelPath, arcFaceModelPath, frcConfig);
            });
        }

        /// <summary>
        /// 对指定图片进行异步分析并存储结果
        /// </summary>
        /// <param name="imagePath">图片文件的物理路径</param>
        /// <param name="resId">资源ID</param>
        /// <param name="terminalId">终端ID</param>
        /// <param name="userId">用户ID</param>
        /// <param name="cancellationToken">取消令牌</param>
        public async Task AnalyzeAndStoreAsync(
            string imagePath,
            long resId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(imagePath))
            {
                LogUtils.Debug("ImageAnalysis", "图片路径为空，跳过分析");
                return;
            }

            if (!File.Exists(imagePath))
            {
                LogUtils.Debug("ImageAnalysis", $"图片文件不存在: {imagePath}");
                return;
            }

            var ext = Path.GetExtension(imagePath).TrimStart('.').ToLower();
            if (!NasHelper.IsImage(ext))
            {
                LogUtils.Debug("ImageAnalysis", $"非图片文件，跳过分析: {imagePath}");
                return;
            }

            var existing = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.res_id == resId)
                .FirstAsync();

            if (existing != null && existing.handle == ScmHandleEnum.Done)
            {
                LogUtils.Debug("ImageAnalysis", $"图片已分析过，跳过: {imagePath}");
                return;
            }

            if (existing == null)
            {
                existing = new NasDocImageDao
                {
                    res_id = resId,
                    path = imagePath,
                    name = Path.GetFileName(imagePath),
                };
                existing.PrepareCreate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Insertable(existing).ExecuteCommandAsync();
            }
            else
            {
                existing.handle = ScmHandleEnum.Doing;
                existing.error_message = null;
                existing.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Updateable(existing).ExecuteCommandAsync();
            }

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                // 1. 生成缩略图
                if (_thumbConfig != null)
                {
                    try
                    {
                        var thumbFilePath = Path.Combine(_thumbConfig.ThumbPath, $"{existing.res_id}.png");
                        var thumbOk = _analyzer.Value.GenerateThumbnail(imagePath, thumbFilePath, _thumbConfig.ThumbSize);
                        if (thumbOk)
                        {
                            existing.thumb_count = 1;
                        }
                    }
                    catch (Exception thumbEx)
                    {
                        LogUtils.Debug("ImageAnalysis", $"缩略图生成失败: {thumbEx.Message}");
                    }
                }

                // 2. 图片分析（主色彩 → EXIF → 人脸识别）
                var result = await _analyzer.Value.AnalyzeImageAsync(imagePath);

                // 若 EXIF 中含有 GPS 坐标，调用 GeocoderService 进行逆地址解析补充结构化地址
                if (_geocoder != null && result.Exif?.Gps != null
                    && result.Exif.Gps.Latitude.HasValue && result.Exif.Gps.Longitude.HasValue)
                {
                    try
                    {
                        result.Exif.Gps = await _geocoder.GetLocationFromGpsAsync(
                            result.Exif.Gps.Latitude.Value,
                            result.Exif.Gps.Longitude.Value,
                            cancellationToken);
                    }
                    catch (Exception geoEx)
                    {
                        LogUtils.Debug("ImageAnalysis", $"逆地址解析失败: {geoEx.Message}");
                    }
                }

                existing.width = result.Width;
                existing.height = result.Height;
                existing.face_count = result.Faces?.Count ?? 0;
                existing.color_count = result.Colors?.Count ?? 0;
                existing.exif_json = result.Exif?.ToJsonString();

                // 3. 保存颜色分析结果
                if (result.Colors != null && result.Colors.Count > 0)
                {
                    await SaveColorsAsync(existing.id, result.Colors);
                }

                // 4. 保存人脸识别结果
                if (result.Faces != null && result.Faces.Count > 0)
                {
                    var features = _analyzer.Value.ExtractAllFaceFeatures(imagePath);
                    await SaveFacesAsync(existing.id, result.Faces, features, imagePath);
                }

                existing.handle = ScmHandleEnum.Done;
                existing.result = ScmResultEnum.Success;
                existing.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Updateable(existing).ExecuteCommandAsync();

                LogUtils.Info("ImageAnalysis", $"图片分析完成：{Path.GetFileName(imagePath)}，" +
                    $"颜色={existing.color_count}，人脸={existing.face_count}");
            }
            catch (OperationCanceledException)
            {
                LogUtils.Debug("ImageAnalysis", $"图片分析已取消: {imagePath}");
            }
            catch (Exception ex)
            {
                LogUtils.Error("ImageAnalysis", $"图片分析失败: {imagePath}", ex.Message);

                existing.handle = ScmHandleEnum.Done;
                existing.result = ScmResultEnum.Failure;
                existing.error_message = ex.Message;
                existing.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Updateable(existing).ExecuteCommandAsync();
            }
        }

        /// <summary>
        /// 批量分析多张图片
        /// </summary>
        public async Task AnalyzeBatchAsync(
            IEnumerable<(string ImagePath, long ResId, long TerminalId)> items,
            int maxConcurrency = 2,
            CancellationToken cancellationToken = default)
        {
            var semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
            var tasks = new List<Task>();

            foreach (var item in items)
            {
                tasks.Add(Task.Run(async () =>
                {
                    await semaphore.WaitAsync(cancellationToken);
                    try
                    {
                        await AnalyzeAndStoreAsync(item.ImagePath, item.ResId, cancellationToken);
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }, cancellationToken));
            }

            await Task.WhenAll(tasks);
        }

        /// <summary>
        /// 重新分析指定资源的图片
        /// </summary>
        public async Task ReanalyzeAsync(long analysisId, string imagePath)
        {
            var existing = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.id == analysisId)
                .FirstAsync();

            if (existing == null) return;

            existing.handle = ScmHandleEnum.Doing;
            existing.error_message = null;
            existing.PrepareUpdate(ScmEnv.DEFAULT_ID);
            await _SqlClient.Updateable(existing).ExecuteCommandAsync();

            _ = AnalyzeAndStoreAsync(imagePath, existing.res_id);
        }

        /// <summary>
        /// 保存颜色分析结果
        /// </summary>
        private async Task SaveColorsAsync(long imageId, List<ColorResult> colors)
        {
            var existingColors = await _SqlClient.Queryable<NasDocImageColorDao>()
                .Where(c => c.image_id == imageId)
                .ToListAsync();

            if (existingColors.Count > 0)
            {
                await _SqlClient.Deleteable<NasDocImageColorDao>()
                    .Where(c => c.image_id == imageId)
                    .ExecuteCommandAsync();
            }

            var colorDaos = new List<NasDocImageColorDao>();
            for (int i = 0; i < colors.Count; i++)
            {
                colorDaos.Add(new NasDocImageColorDao
                {
                    image_id = imageId,
                    od = i + 1,
                    r = colors[i].R,
                    g = colors[i].G,
                    b = colors[i].B,
                    hex = colors[i].Hex,
                    name = colors[i].Name,
                    percentage = colors[i].Percentage
                });
                colorDaos[i].PrepareCreate(ScmEnv.DEFAULT_ID);
            }

            if (colorDaos.Count > 0)
            {
                await _SqlClient.Insertable(colorDaos).ExecuteCommandAsync();
            }
        }

        /// <summary>
        /// 保存人脸检测结果并进行分组
        /// </summary>
        private async Task SaveFacesAsync(long analysisId, List<FaceDetectionResult> faces, List<float[]> features, string imagePath)
        {
            var existingFaces = await _SqlClient.Queryable<NasDocImageFaceDao>()
                .Where(f => f.image_id == analysisId)
                .ToListAsync();

            if (existingFaces.Count > 0)
            {
                await _SqlClient.Deleteable<NasDocImageFaceDao>()
                    .Where(f => f.image_id == analysisId)
                    .ExecuteCommandAsync();
            }

            // 准备人脸图片保存目录
            var facesDir = _frcConfig.FaceFilePath;
            Directory.CreateDirectory(facesDir);

            var faceDaos = new List<NasDocImageFaceDao>();
            for (int i = 0; i < faces.Count; i++)
            {
                var face = faces[i];
                var feature = i < features.Count ? features[i] : null;

                // 裁剪人脸图片并保存
                var fileName = $"{analysisId}_{i + 1}.jpg";
                var faceImagePath = Path.Combine(facesDir, fileName);
                var saved = await _faceImageSaver.SaveAsync(imagePath, face.BoundingBox, faceImagePath);
                var faceImageName = saved ? fileName : null;

                var faceDao = new NasDocImageFaceDao
                {
                    image_id = analysisId,
                    od = i + 1,
                    confidence = face.Confidence,
                    box_x = face.BoundingBox.X,
                    box_y = face.BoundingBox.Y,
                    box_width = face.BoundingBox.Width,
                    box_height = face.BoundingBox.Height,
                    face_image = faceImageName,
                    feature_vector = FloatArrayToBytes(feature),
                    is_grouped = ScmBoolEnum.False
                };
                faceDao.PrepareCreate(ScmEnv.DEFAULT_ID);

                faceDaos.Add(faceDao);
            }

            if (faceDaos.Count > 0)
            {
                await _SqlClient.Insertable(faceDaos).ExecuteCommandAsync();
            }

            for (int i = 0; i < faceDaos.Count; i++)
            {
                if (faceDaos[i].feature_vector == null) continue;

                var feature = BytesToFloatArray(faceDaos[i].feature_vector);
                var matchedGroup = await FindOrCreateFaceGroupAsync(feature, faceDaos[i].id);
                if (matchedGroup != null)
                {
                    faceDaos[i].face_group_id = matchedGroup.id;
                    faceDaos[i].is_grouped = ScmBoolEnum.True;
                    matchedGroup.face_count++;
                    matchedGroup.PrepareUpdate(ScmEnv.DEFAULT_ID);
                    await _SqlClient.Updateable(matchedGroup).ExecuteCommandAsync();
                    await _SqlClient.Updateable(faceDaos[i]).ExecuteCommandAsync();
                }
            }
        }

        /// <summary>
        /// 查找匹配的人脸分组，找不到则创建新分组
        /// </summary>
        private async Task<NasDocImageFaceGroupDao> FindOrCreateFaceGroupAsync(float[] feature, long faceId)
        {
            if (feature == null || feature.Length == 0)
            {
                return null;
            }

            var groups = await _SqlClient.Queryable<NasDocImageFaceGroupDao>()
                .Where(g => g.row_status == ScmRowStatusEnum.Enabled)
                .ToListAsync();

            foreach (var group in groups)
            {
                if (group.face_id == 0) continue;

                var representativeFace = await _SqlClient.Queryable<NasDocImageFaceDao>()
                    .Where(f => f.id == group.face_id)
                    .FirstAsync();

                if (representativeFace == null || representativeFace.feature_vector == null) continue;

                var storedFeature = BytesToFloatArray(representativeFace.feature_vector);
                if (storedFeature == null) continue;

                var similarity = CalculateCosineSimilarity(feature, storedFeature);
                if (similarity >= _similarityThreshold)
                {
                    return group;
                }
            }

            var newGroup = new NasDocImageFaceGroupDao
            {
                face_id = faceId
            };
            newGroup.PrepareCreate(ScmEnv.DEFAULT_ID);
            await _SqlClient.Insertable(newGroup).ExecuteCommandAsync();

            return newGroup;
        }

        /// <summary>
        /// 计算余弦相似度
        /// </summary>
        private float CalculateCosineSimilarity(float[] vec1, float[] vec2)
        {
            if (vec1 == null || vec2 == null) return 0;

            float dotProduct = 0, norm1 = 0, norm2 = 0;
            int minLen = Math.Min(vec1.Length, vec2.Length);

            for (int i = 0; i < minLen; i++)
            {
                dotProduct += vec1[i] * vec2[i];
                norm1 += vec1[i] * vec1[i];
                norm2 += vec2[i] * vec2[i];
            }

            if (norm1 == 0 || norm2 == 0) return 0;
            return dotProduct / (float)(Math.Sqrt(norm1) * Math.Sqrt(norm2));
        }

        /// <summary>
        /// float数组转字节数组
        /// </summary>
        private byte[] FloatArrayToBytes(float[] array)
        {
            if (array == null || array.Length == 0) return null;
            var bytes = new byte[array.Length * sizeof(float)];
            Buffer.BlockCopy(array, 0, bytes, 0, bytes.Length);
            return bytes;
        }

        /// <summary>
        /// 字节数组转float数组
        /// </summary>
        private float[] BytesToFloatArray(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return null;
            var array = new float[bytes.Length / sizeof(float)];
            Buffer.BlockCopy(bytes, 0, array, 0, bytes.Length);
            return array;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            if (_analyzer.IsValueCreated)
            {
                _analyzer.Value.Dispose();
            }
        }
    }
}
