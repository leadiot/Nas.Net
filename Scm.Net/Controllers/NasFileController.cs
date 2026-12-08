using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Filters;
using Com.Scm.Http;
using Com.Scm.Nas;
using Com.Scm.Nas.Sync;
using Com.Scm.Ur;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using MimeKit;
using SqlSugar;
using System.Text;
using System.Text.RegularExpressions;

namespace Com.Scm.Controllers
{
    /// <summary>
    /// Nas服务器相关文件服务
    /// /Api/Nas/df/id，文件下载
    /// /Api/Nas/vf/id，文件查看
    /// /Api/Nas/info，获取文件信息
    /// /Api/Nas/file，小文件上传
    /// /Api/Nas/chunk，分块上传
    /// /Api/Nas/check，上传校验
    /// /Api/Nas/merge，
    /// </summary>
    [AllowAnonymous]
    [ApiExplorerSettings(GroupName = "scm")]
    public class NasFileController : ApiController
    {
        private EnvConfig _EnvConfig;
        private ISqlSugarClient _SqlClient;

        public NasFileController(EnvConfig envConfig, ISqlSugarClient sqlClient)
        {
            _EnvConfig = envConfig;
            _SqlClient = sqlClient;
        }

        /// <summary>
        /// 获取文件信息
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("info/{id}")]
        public async Task<ScmFileDto> FileInfoAsync(long id)
        {
            LogUtils.Debug("获取文件信息：" + id);

            var docDao = await _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.id == id)
                .FirstAsync();
            if (docDao == null)
            {
                throw new BusinessException("记录不存在！");
            }

            var userDao = await _SqlClient.Queryable<UserDao>()
                .Where(a => a.id == docDao.user_id)
                .FirstAsync();
            if (userDao == null)
            {
                throw new BusinessException("用户不存在！");
            }

            // 1. 定义文件存储的根路径
            var filePath = _EnvConfig.GetDataPath($"/Nas/{userDao.codes}" + docDao.path);

            // 2. 校验文件是否存在
            var fileInfo = new FileInfo(filePath);
            if (!fileInfo.Exists)
            {
                throw new BusinessException("文件不存在！");
            }

            var dto = new ScmFileDto
            {
                name = docDao.name,
                path = docDao.path,
                size = fileInfo.Length,
                hash = docDao.hash
            };

            return dto;
        }

        #region 文件查看
        /// <summary>
        /// 文件预览（自动根据文件类型选择最佳响应方式）
        /// 文本/代码文件：小文件直接返回UTF-8内容，大文件流式输出
        /// 音视频/图片等：流式输出 + HTTP Range 支持（边下边播、进度拖拽）
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [NoJsonResult]
        [HttpGet("vf/{id}")]
        public async Task<IActionResult> ViewFileAsync(long id)
        {
            LogUtils.Debug("文件预览：" + id);

            var docDao = await _SqlClient.Queryable<SyncResFileDao>()
                //.Where(a => a.id == id && a.is_delete == ScmBoolEnum.False && a.row_status == ScmRowStatusEnum.Enabled)
                .Where(a => a.id == id && a.row_status == ScmRowStatusEnum.Enabled)
                .FirstAsync();
            if (docDao == null)
            {
                throw new FileNotFoundException("文件不存在！");
            }

            var userDao = await _SqlClient.Queryable<UserDao>()
                .Where(a => a.id == docDao.user_id)
                .FirstAsync();
            if (userDao == null)
            {
                throw new FileNotFoundException("文件不存在！");
            }

            var filePath = _EnvConfig.GetDataPath($"/Nas/{userDao.codes}" + docDao.path);
            if (!System.IO.File.Exists(filePath))
            {
                throw new FileNotFoundException("文件不存在！");
            }

            // 文本/代码文件：较小时直接读取返回（确保UTF-8编码正确）
            if (docDao.kind == ScmFileKindEnum.Text || docDao.kind == ScmFileKindEnum.Code)
            {
                var fileInfo = new FileInfo(filePath);
                if (fileInfo.Length <= NasEnv.MAX_CHUNK_SIZE)
                {
                    Response.Headers.Append("Content-Encoding", Encoding.UTF8.WebName);
                    return Content(FileUtils.ReadText(filePath));
                }
            }

            // 其他所有文件（音视频、图片、大文本等）：流式输出 + Range 支持
            var contentDisposition = new ContentDispositionHeaderValue("inline")
            {
                FileName = docDao.name,
                FileNameStar = docDao.name
            };
            Response.Headers[HeaderNames.ContentDisposition] = contentDisposition.ToString();

            var contentType = MimeTypes.GetMimeType(filePath);
            return PhysicalFile(filePath, contentType, enableRangeProcessing: true);
        }
        #endregion

        #region 文件下载
        /// <summary>
        /// 文件下载（支持断点续传）
        /// 通过 HTTP Range + PhysicalFile 流式输出，任意大小文件均可安全下载
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [NoJsonResult]
        [HttpGet("df/{id}")]
        public async Task<IActionResult> DownloadFileAsync(long id)
        {
            LogUtils.Debug("文件下载：" + id);

            var docDao = await _SqlClient.Queryable<SyncResFileDao>()
                //.Where(a => a.id == id && a.is_delete == ScmBoolEnum.False && a.row_status == ScmRowStatusEnum.Enabled)
                .Where(a => a.id == id && a.row_status == ScmRowStatusEnum.Enabled)
                .FirstAsync();
            if (docDao == null)
            {
                return NotFound();
            }

            var userDao = await _SqlClient.Queryable<UserDao>()
                .Where(a => a.id == docDao.user_id)
                .FirstAsync();
            if (userDao == null)
            {
                return NotFound();
            }

            var filePath = _EnvConfig.GetDataPath($"/Nas/{userDao.codes}" + docDao.path);
            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            // attachment 触发浏览器下载，Range 支持断点续传
            return PhysicalFile(filePath, HttpContentType.APPLICATION_OCTET_STREAM, docDao.name, enableRangeProcessing: true);
        }
        #endregion

        #region 文件上传
        #region 小文件上传
        [HttpPost("file")]
        public async Task<bool> UploadSmallAsync(ScmUploadRequest request)
        {
            var file = request.file;
            if (file == null)
            {
                LogUtils.Debug("上传文件为空！");
                throw new BusinessException("上传文件为空！");
            }

            if (file.Length > NasEnv.MAX_CHUNK_SIZE)
            {
                LogUtils.Debug("文件的内容过大！");
                throw new BusinessException("文件的内容过大！");
            }

            var name = (request.file_name ?? file.FileName).ToLower();
            if (!Regex.IsMatch(name, @"^\w{64}[.]nas$"))
            {
                LogUtils.Debug("无效的文件名称！");
                throw new BusinessException("无效的文件名称！");
            }

            //var exts = Path.GetExtension(file.FileName).ToLower();
            //if (!IsAcceptExts(exts))
            //{
            //    response.SetFailure("不支持的文件类型！");
            //    return response;
            //}

            var dstFile = _EnvConfig.GetTempPath(name);
            using (var stream = System.IO.File.OpenWrite(dstFile))
            {
                await file.CopyToAsync(stream);
            }

            LogUtils.Debug("文件上传成功：" + name);
            return true;
        }
        #endregion

        #region 大文件上传
        /// <summary>
        /// 分块上传，
        /// 上传文件名称必须满足：64位哈希值.分块序号（如：1.chunk）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("chunk")]
        public async Task<bool> UploadChunkAsync(ScmUploadRequest request)
        {
            var file = request.file;
            if (file == null)
            {
                LogUtils.Debug("上传文件为空！");
                throw new BusinessException("上传文件为空！");
            }

            if (file.Length > NasEnv.MAX_CHUNK_SIZE)
            {
                LogUtils.Debug("文件的内容过大！");
                throw new BusinessException("文件的内容过大！");
            }

            var hash = request.hash ?? "";
            if (!Regex.IsMatch(hash, @"^\w{64}$"))
            {
                LogUtils.Debug("无效的文件摘要！");
                throw new BusinessException("无效的文件摘要！");
            }

            var name = (request.file_name ?? file.FileName).ToLower();
            if (!Regex.IsMatch(name, @"^\d+[.]chunk$"))
            {
                LogUtils.Debug("无效的文件名称！");
                throw new BusinessException("无效的文件名称！");
            }

            var dstPath = _EnvConfig.GetTempPath(hash);
            FileUtils.CreateDir(dstPath);
            var dstFile = FileUtils.Combine(dstPath, name);
            using (var stream = System.IO.File.OpenWrite(dstFile))
            {
                await file.CopyToAsync(stream);
            }

            LogUtils.Debug("文件上传成功：" + name);
            return true;
        }

        /// <summary>
        /// 上传校验
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("check/{hash}")]
        public async Task<List<ScmFileDto>> UploadCheckAsync(string hash)
        {
            if (hash == null || !Regex.IsMatch(hash, @"^\w{64}$"))
            {
                LogUtils.Debug("无效的文件摘要！");
                throw new BusinessException("无效的文件摘要！");
            }

            var list = new List<ScmFileDto>();

            var dstPath = _EnvConfig.GetTempPath(hash);
            if (FileUtils.ExistsDir(dstPath))
            {
                var files = Directory.GetFiles(dstPath, "*.chunk").OrderBy(a => a).ToList();
                foreach (var file in files)
                {
                    list.Add(new ScmFileDto
                    {
                        name = FileUtils.GetFileName(file)
                    });
                }
            }

            return list;
        }

        /// <summary>
        /// 文件合并
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("merge/{hash}")]
        public async Task<bool> UploadMergeAsync(string hash)
        {
            if (hash == null || !Regex.IsMatch(hash, @"^\w{64}$"))
            {
                LogUtils.Debug("无效的文件摘要！");
                throw new BusinessException("无效的文件摘要！");
            }

            var dstPath = _EnvConfig.GetTempPath(hash);
            if (!FileUtils.ExistsDir(dstPath))
            {
                LogUtils.Debug("分块目录不存在：" + hash);
                throw new BusinessException($"分块目录不存在！");
            }

            var name = hash + ".nas";

            var files = Directory.GetFiles(dstPath, "*.chunk").OrderBy(a => a).ToList();
            var dstFile = _EnvConfig.GetTempPath(name);
            using (var stream = System.IO.File.OpenWrite(dstFile))
            {
                foreach (var file in files)
                {
                    using (var srcStream = System.IO.File.OpenRead(file))
                    {
                        await srcStream.CopyToAsync(stream);
                    }
                }
            }

            // 删除分块文件
            FileUtils.DeleteDir(dstPath, true);

            LogUtils.Debug("文件合并完成：" + name);
            return true;
        }
        #endregion
        #endregion
    }
}
