using Com.Scm.Config;
using Com.Scm.Enums;
using Com.Scm.Nas.Color;
using Com.Scm.Nas.Config;
using Com.Scm.Nas.Doc.Image;
using Com.Scm.Nas.Doc.ImageDate;
using Com.Scm.Nas.Exif;
using Com.Scm.Nas.Face;
using Com.Scm.Nas.Geo;
using Com.Scm.Nas.Image;
using Com.Scm.Service;
using Com.Scm.Utils;
using SqlSugar;
using System.Text.RegularExpressions;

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

        private NasDocImageDateHelper _DateHelper;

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

            var imageDao = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.res_id == resId)
                .FirstAsync();

            if (imageDao == null)
            {
                imageDao = new NasDocImageDao
                {
                    res_id = resId,
                    path = imagePath,
                    name = Path.GetFileName(imagePath),
                    format = ext,
                    ratio = "",
                };
                imageDao.PrepareCreate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Insertable(imageDao).ExecuteCommandAsync();
            }
            else
            {
                if (imageDao.handle == ScmHandleEnum.Done)
                {
                    LogUtils.Debug("ImageAnalysis", $"图片已分析过，跳过: {imagePath}");
                    return;
                }

                imageDao.handle = ScmHandleEnum.Doing;
                imageDao.error_message = null;
                imageDao.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Updateable(imageDao).ExecuteCommandAsync();
            }

            if (_DateHelper == null)
            {
                _DateHelper = new NasDocImageDateHelper(_SqlClient);
            }
            var createDate = _DateHelper.GetFileDate(imageDao.create_time);
            imageDao.create_date = await _DateHelper.IncrementAsync(NasImageDateEnum.CreateDate, createDate);

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                // 图片分析（缩略图 → 主色彩 → EXIF → 人脸识别），只加载一次图片
                var thumbPath = _thumbConfig != null
                    ? Path.Combine(_thumbConfig.ThumbPath, $"{imageDao.res_id}.png")
                    : null;

                var result = await _analyzer.Value.AnalyzeImageAsync(
                    imagePath,
                    extractFeatures: true,
                    thumbnailPath: thumbPath,
                    thumbnailSize: _thumbConfig?.ThumbSize ?? 160,
                    fitWidth: _thumbConfig?.FitWidth ?? false);

                // 1. 保存图片基础信息（格式、宽高和宽高比）
                imageDao.format = ext;

                // 保存图片宽高信息
                imageDao.width = result.Width;
                imageDao.height = result.Height;

                // 计算宽高比并保存
                var ratio = NasUtils.GetAspectRatio(result.Width, result.Height);
                imageDao.ratio = ratio.ToString();

                // 2. 若 EXIF 中含有 GPS 坐标，调用 GeocoderService 进行逆地址解析补充结构化地址
                if (result.Exif != null)
                {
                    await SaveExifAsync(imageDao, result.Exif, cancellationToken);
                }

                // 3. 保存颜色分析结果
                if (result.Colors != null && result.Colors.Count > 0)
                {
                    imageDao.color_count = result.Colors.Count;
                    await SaveColorsAsync(imageDao.id, result.Colors);
                }

                // 4. 保存人脸识别结果
                if (result.Faces != null && result.Faces.Count > 0)
                {
                    imageDao.face_count = result.Faces.Count;
                    await SaveFacesAsync(imageDao.id, result.Faces, result.FaceFeatures, imagePath);
                }

                imageDao.handle = ScmHandleEnum.Done;
                imageDao.result = ScmResultEnum.Success;
                imageDao.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Updateable(imageDao).ExecuteCommandAsync();

                LogUtils.Info("ImageAnalysis", $"图片分析完成：{Path.GetFileName(imagePath)}，" +
                    $"颜色={imageDao.color_count}，人脸={imageDao.face_count}");
            }
            catch (OperationCanceledException)
            {
                LogUtils.Debug("ImageAnalysis", $"图片分析已取消: {imagePath}");
            }
            catch (Exception ex)
            {
                LogUtils.Error("ImageAnalysis", $"图片分析失败: {imagePath}", ex.Message);

                imageDao.handle = ScmHandleEnum.Done;
                imageDao.result = ScmResultEnum.Failure;
                imageDao.error_message = ex.Message;
                imageDao.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Updateable(imageDao).ExecuteCommandAsync();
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

            foreach (var faceDao in faceDaos)
            {
                if (faceDao.feature_vector == null) continue;

                var feature = BytesToFloatArray(faceDao.feature_vector);
                var matchedGroup = await FindOrCreateFaceGroupAsync(feature, faceDao.id);
                if (matchedGroup != null)
                {
                    faceDao.face_group_id = matchedGroup.id;
                    faceDao.is_grouped = ScmBoolEnum.True;
                    matchedGroup.face_count++;
                    matchedGroup.PrepareUpdate(ScmEnv.DEFAULT_ID);
                    await _SqlClient.Updateable(matchedGroup).ExecuteCommandAsync();
                    await _SqlClient.Updateable(faceDao).ExecuteCommandAsync();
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
        /// 保存EXIF信息并进行逆地址解析
        /// </summary>
        /// <param name="imageDao"></param>
        /// <param name="exif"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        private async Task SaveExifAsync(NasDocImageDao imageDao, ExifData exif, CancellationToken cancellationToken = default)
        {
            imageDao.exif_json = exif.ToJsonString();

            if (IsDateTime(exif.DateTimeOriginal))
            {
                var time = ParseDateTime(exif.DateTimeOriginal);
                imageDao.shoot_time = TimeUtils.GetUnixTime(time);
                var shootDate = _DateHelper.GetFileDate(time);
                imageDao.shoot_date = await _DateHelper.IncrementAsync(NasImageDateEnum.ShootDate, shootDate);
            }

            if (_geocoder == null)
            {
                return;
            }

            var gps = exif.Gps;
            if (gps == null || !gps.Latitude.HasValue || !gps.Longitude.HasValue)
            {
                return;
            }

            try
            {
                gps = await _geocoder.GetLocationFromGpsAsync(
                    gps.Latitude.Value,
                    gps.Longitude.Value,
                    cancellationToken);

                exif.Gps = gps;
                imageDao.lat = gps.Latitude ?? 0;
                imageDao.lng = gps.Longitude ?? 0;
                imageDao.country = gps.Country;
                imageDao.province = gps.Province;
                imageDao.city = gps.City;
                imageDao.address = gps.Address;
                imageDao.location = exif.Gps.Location;
            }
            catch (Exception geoEx)
            {
                LogUtils.Debug("ImageAnalysis", $"逆地址解析失败: {geoEx.Message}");
            }
        }

        /// <summary>
        /// EXIF专用日期时间格式
        /// </summary>
        /// <param name="s"></param>
        /// <returns></returns>
        public static bool IsDateTime(string s)
        {
            if (s == null)
            {
                return false;
            }

            return Regex.IsMatch(s, "^\\d{4}[:]\\d{1,2}[:]\\d{1,2}\\s\\d{2}[-:]\\d{1,2}[-:]\\d{1,2}$");
        }

        public static DateTime ParseDateTime(string time)
        {
            var arr = time.Split(' ');

            var date = arr[0].Replace(':', '-');
            return DateTime.ParseExact(date + ' ' + arr[1], "yyyy-MM-dd HH:mm:ss", null);
        }

        /// <summary>
        /// 查找或创建拍摄日期记录
        /// </summary>
        /// <param name="shootTime"></param>
        /// <returns></returns>
        private async Task<NasDocImageDateDao> FindOrCreateShootDateAsync(DateTime shootTime)
        {
            var date = shootTime.ToString("yyyy-MM");

            var dao = await _SqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == NasImageDateEnum.ShootDate && a.date == date && a.row_status == ScmRowStatusEnum.Enabled)
                .FirstAsync();

            if (dao == null)
            {
                dao = new NasDocImageDateDao();
                dao.type = NasImageDateEnum.ShootDate;
                dao.date = date;
                dao.qty = 1;
                dao.PrepareCreate(ScmEnv.DEFAULT_ID);
                await _SqlClient.Insertable(dao).ExecuteCommandAsync();
                return dao;
            }

            dao.qty += 1;
            dao.PrepareUpdate(ScmEnv.DEFAULT_ID);
            await _SqlClient.Updateable(dao).ExecuteCommandAsync();

            return dao;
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

        private bool _Rebuinding = false;
        public async Task RebuildImageDateAsync()
        {
            if (_Rebuinding) return;

            _Rebuinding = true;

            try
            {
                await RebuildImageShootDateAsync();
                await RebuildImageChangeDateAsync();
                await RebuildImageCreateDateAsync();
            }
            finally
            {
                _Rebuinding = false;
            }
        }

        private async Task RebuildImageChangeDateAsync()
        {
            var dateList = await _SqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == NasImageDateEnum.ChangeDate)
                .ToListAsync();
            foreach (var date in dateList)
            {
                date.qty = 0;
            }

            var dataList = await _SqlClient.Queryable<NasDocImageDao>()
                .GroupBy(a => a.change_date)
                .Select(a => new { a.change_date, qty = SqlFunc.AggregateCount(a.id) })
                .ToListAsync();

            foreach (var data in dataList)
            {
                var dao = dateList.Find(a => a.id == data.change_date);
                if (dao != null)
                {
                    dao.qty = data.qty;
                }
            }

            _SqlClient.Updateable(dateList).ExecuteCommand();
        }

        private async Task RebuildImageCreateDateAsync()
        {
            var dateList = await _SqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == NasImageDateEnum.CreateDate)
                .ToListAsync();
            foreach (var date in dateList)
            {
                date.qty = 0;
            }

            var dataList = await _SqlClient.Queryable<NasDocImageDao>()
                .GroupBy(a => a.create_date)
                .Select(a => new { a.create_date, qty = SqlFunc.AggregateCount(a.id) })
                .ToListAsync();

            foreach (var data in dataList)
            {
                var dao = dateList.Find(a => a.id == data.create_date);
                if (dao != null)
                {
                    dao.qty = data.qty;
                }
            }

            _SqlClient.Updateable(dateList).ExecuteCommand();
        }

        private async Task RebuildImageShootDateAsync()
        {
            var dateList = await _SqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == NasImageDateEnum.ShootDate)
                .ToListAsync();
            foreach (var date in dateList)
            {
                date.qty = 0;
            }

            var dataList = await _SqlClient.Queryable<NasDocImageDao>()
                .GroupBy(a => a.shoot_date)
                .Select(a => new { a.shoot_date, qty = SqlFunc.AggregateCount(a.id) })
                .ToListAsync();

            foreach (var data in dataList)
            {
                var dao = dateList.Find(a => a.id == data.shoot_date);
                if (dao != null)
                {
                    dao.qty = data.qty;
                }
            }

            _SqlClient.Updateable(dateList).ExecuteCommand();
        }
    }
}
