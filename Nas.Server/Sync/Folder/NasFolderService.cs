using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Filters;
using Com.Scm.Mqtt;
using Com.Scm.Nas.Cfg;
using Com.Scm.Nas.Doc.ImageAnalysis;
using Com.Scm.Nas.Log;
using Com.Scm.Nas.Res;
using Com.Scm.Nas.Sync.Dvo;
using Com.Scm.Nas.Sync.Folder.Rnr;
using Com.Scm.Service;
using Com.Scm.Sys.Config;
using Com.Scm.Token;
using Com.Scm.Ur;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Sync.Folder
{
    /// <summary>
    /// 终端文件同步服务
    /// </summary>
    [NoAuditLog]
    [AllowAnonymous]
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasFolderService : AppService
    {
        private IJwtTokenHolder _JwtHolder;
        private readonly IMqttPublisher _Publisher;
        private readonly IImageAnalysisQueue _ImageAnalysisQueue;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="sqlClient"></param>
        /// <param name="nasConfig"></param>
        /// <param name="resHolder"></param>
        /// <param name="imageAnalysisQueue"></param>
        public NasFolderService(ISqlSugarClient sqlClient,
            EnvConfig envConfig,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher,
            IImageAnalysisQueue imageAnalysisQueue)
        {
            _SqlClient = sqlClient;
            _EnvConfig = envConfig;
            _JwtHolder = jwtHolder;
            _ResHolder = resHolder;
            _Publisher = publisher;
            _ImageAnalysisQueue = imageAnalysisQueue;
        }

        #region 对外接口
        /// <summary>
        /// 数据初始化
        /// </summary>
        /// <returns></returns>
        public async Task<List<SyncResFileDao>> PostInitAsync()
        {
            var token = _JwtHolder.GetToken();

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null || terminalDao.IsExpired())
            {
                return null;
            }

            var dirList = new List<SyncResFileDao>();
            // 设备
            var deviceDao = CreateSpecialDirDao(terminalDao, NasEnv.NodeDevices, "设备", NasEnv.PathDevices, ScmFileKindEnum.Folder);
            dirList.Add(deviceDao);
            // 公共
            var publicDao = CreateSpecialDirDao(terminalDao, NasEnv.NodePublic, "公共", NasEnv.PathPublic, ScmFileKindEnum.Folder);
            dirList.Add(publicDao);
            // 私密
            var secretDao = CreateSpecialDirDao(terminalDao, NasEnv.NodeSecret, "私密", NasEnv.PathSecret, ScmFileKindEnum.Folder);
            dirList.Add(secretDao);
            // 下载
            //dao = CreateSpecialDirDao(terminalDao, NasEnv.NodeDownloads, "下载", NasEnv.PathDownloads, ScmFileKindEnum.Folder);
            //dirList.Add(dao);
            // 应用
            //dao = CreateSpecialDirDao(terminalDao, NasEnv.NodeApps, "应用", NasEnv.PathApps, ScmFileKindEnum.Folder);
            //dirList.Add(dao);
            // 回收站
            var trashDao = CreateSpecialDirDao(terminalDao, NasEnv.NodeTrash, "回收站", NasEnv.PathTrash, ScmFileKindEnum.Folder);
            dirList.Add(trashDao);

            // 首次初始化时，将运行环境 init/nas 目录导入公开目录，形成演示数据
            InitPublicSamples(terminalDao, publicDao);

            return dirList;
        }

        /// <summary>
        /// 创建特殊目录（如：回收站、收藏夹等）
        /// </summary>
        /// <param name="token"></param>
        /// <param name="name"></param>
        /// <param name="path"></param>
        /// <param name="kind"></param>
        /// <returns></returns>
        private SyncResFileDao CreateSpecialDirDao(ScmUrTerminalDao token, string name, string label, string path, ScmFileKindEnum kind)
        {
            var dao = _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.path == path && a.user_id == token.user_id)
                .First();

            if (dao == null)
            {
                dao = new SyncResFileDao();
                dao.user_id = token.user_id;
                dao.type = ScmFileTypeEnum.Dir;
                dao.kind = kind;
                dao.name = name;
                dao.label = label;
                dao.path = path;
                dao.dir_id = NasEnv.DEF_SERVER_DIR_ID;
                dao.PrepareCreate(token.user_id);
                _SqlClient.Insertable(dao).ExecuteCommand();
            }

            return dao;
        }

        #region 数据初始化
        private const string TAG_INIT_SAMPLE = "演示数据";

        /// <summary>
        /// 初始化演示数据
        /// 说明：仅当公开目录下无任何记录时，扫描运行环境 init/nas 目录并导入
        /// </summary>
        /// <param name="token"></param>
        /// <param name="publicDao">公开目录</param>
        private void InitPublicSamples(ScmUrTerminalDao token, SyncResFileDao publicDao)
        {
            var key = "public";
            var configDao = _SqlClient.Queryable<ConfigDao>()
                .Where(a => a.user_id == token.user_id && a.key == key)
                .First();
            if (configDao != null)
            {
                return;
            }
            configDao = new ConfigDao();
            configDao.user_id = token.user_id;
            configDao.client = ScmClientTypeEnum.Web;
            configDao.key = key;
            configDao.value = TimeUtils.GetUnixTime().ToString();
            _SqlClient.Insert(configDao);

            var sourceDir = _EnvConfig.GetInitPath("nas");
            if (!FileUtils.ExistsDir(sourceDir))
            {
                LogUtils.Info(TAG_INIT_SAMPLE, "演示数据目录不存在", sourceDir);
                return;
            }

            var count = ImportSamples(token, publicDao, new DirectoryInfo(sourceDir), NasEnv.PathPublic);
            LogUtils.Info(TAG_INIT_SAMPLE, "演示数据导入完成", $"{count}");
        }

        /// <summary>
        /// 递归导入演示数据
        /// </summary>
        /// <param name="token"></param>
        /// <param name="parentDao">上级目录</param>
        /// <param name="dir">物理目录</param>
        /// <param name="parentPath">上级虚拟路径</param>
        /// <returns>导入的记录数</returns>
        private int ImportSamples(ScmUrTerminalDao token, SyncResFileDao parentDao, DirectoryInfo dir, string parentPath)
        {
            var count = 0;

            foreach (var subDir in dir.GetDirectories())
            {
                var path = parentPath + NasEnv.WebSeparator + subDir.Name;
                var dirDao = GetDirDaoByName(token.user_id, parentDao.id, subDir.Name);
                if (dirDao == null)
                {
                    dirDao = AddResDirDao(token, parentDao.id, subDir.Name, path);
                    count++;
                }

                count += ImportSamples(token, dirDao, subDir, path);
            }

            foreach (var file in dir.GetFiles())
            {
                var path = parentPath + NasEnv.WebSeparator + file.Name;
                if (GetResFileDaoByPath(token.user_id, path, ScmFileTypeEnum.Doc) != null)
                {
                    continue;
                }

                var dao = new SyncResFileDao
                {
                    user_id = token.user_id,
                    type = ScmFileTypeEnum.Doc,
                    kind = GetFileKind(file.Name),
                    name = file.Name,
                    path = path,
                    hash = "",
                    size = file.Length,
                    modify_time = new DateTimeOffset(file.LastWriteTime).ToUnixTimeSeconds(),
                    dir_id = parentDao.id,
                };
                dao.PrepareCreate(token.user_id);
                _SqlClient.Insertable(dao).ExecuteCommand();
                count++;

                CopySampleFile(token, file, path);
            }

            return count;
        }

        /// <summary>
        /// 复制演示文件到用户目录
        /// </summary>
        /// <param name="token"></param>
        /// <param name="file"></param>
        /// <param name="path">虚拟绝对路径</param>
        private void CopySampleFile(ScmUrTerminalDao token, FileInfo file, string path)
        {
            var dstFile = GetNativePath(token, path);
            if (string.IsNullOrEmpty(dstFile) || File.Exists(dstFile))
            {
                return;
            }

            FileUtils.CreateDir(Path.GetDirectoryName(dstFile));
            file.CopyTo(dstFile, true);
        }
        #endregion

        /// <summary>
        /// 获取同步目录列表
        /// </summary>
        /// <returns></returns>
        public async Task<List<NasCfgFolderDto>> GetFolderAsync()
        {
            var token = _JwtHolder.GetToken();

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null || terminalDao.IsExpired())
            {
                return null;
            }

            var list = await _SqlClient.Queryable<NasCfgFolderDao>()
                .Where(a => a.terminal_id == terminalDao.id && a.row_status == Enums.ScmRowStatusEnum.Enabled)
                .Select<NasCfgFolderDto>()
                .ToListAsync();

            return list;
        }

        /// <summary>
        /// 更新同步目录
        /// </summary>
        /// <param name="dto"></param>
        /// <returns></returns>
        public async Task<NasCfgFolderDto> PostFolderAsync(NasCfgFolderDto dto)
        {
            var token = _JwtHolder.GetToken();

            if (string.IsNullOrEmpty(dto.name))
            {
                return null;
            }

            if (string.IsNullOrEmpty(dto.remote_path))
            {
                return null;
            }

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null || terminalDao.IsExpired())
            {
                return null;
            }

            var path = SyncCfgFolderDao.GetStoragePath(dto.remote_node, dto.remote_path);

            // 先根据ID判断是否为更新
            var dao = await _SqlClient.Queryable<SyncCfgFolderDao>().FirstAsync(a => a.id == dto.id);
            if (dao == null)
            {
                // ID不存在时，判断是否有相同设备下的本地目录
                dao = await _SqlClient.Queryable<SyncCfgFolderDao>()
                    .Where(a => a.terminal_id == token.terminal_id && a.local_path == dto.local_path)
                    .FirstAsync();
            }

            if (dao == null)
            {
                dao = dto.Adapt<SyncCfgFolderDao>();
                dao.user_id = terminalDao.user_id;
                dao.terminal_id = terminalDao.id;
                dao.path = path;
                dao.PrepareCreate(terminalDao.user_id);
                await _SqlClient.Insertable(dao).ExecuteCommandAsync();
            }
            else
            {
                dao = dto.Adapt(dao);
                dao.user_id = terminalDao.user_id;
                dao.terminal_id = terminalDao.id;
                dao.path = path;
                dao.row_status = Enums.ScmRowStatusEnum.Enabled;
                dao.PrepareUpdate(terminalDao.user_id);
                await _SqlClient.Updateable(dao).ExecuteCommandAsync();
            }

            var list = new List<SyncResFileDao>();
            var dirDao = CreateRecursiveDirDao(terminalDao, path, list);

            // 回写
            dao.res_id = dirDao.id;
            await _SqlClient.Updateable(dao).ExecuteCommandAsync();

            var rPath = GetNativePath(terminalDao, path);
            FileUtils.CreateDir(rPath);

            dto.id = dao.id;
            dto.res_id = dao.res_id;

            return dto;
        }

        /// <summary>
        /// 检查指定HASH是否存在
        /// </summary>
        /// <param name="hash"></param>
        /// <returns></returns>
        [HttpGet("{hash}")]
        public async Task<bool> GetQueryAsync(string hash)
        {
            var exists = await _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.hash == hash)
                .AnyAsync();

            return true;
        }

        /// <summary>
        /// 获取指定目录的最大日志ID
        /// </summary>
        /// <param name="folderId"></param>
        /// <returns></returns>
        [HttpGet("{folderId}")]
        public async Task<long> GetLatestLogIdAsync(long folderId)
        {
            var dao = await _SqlClient.Queryable<SyncLogFolderDao>()
                .Where(a => a.folder_id == folderId && a.row_status == Enums.ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.id, OrderByType.Desc)
                .FirstAsync();

            return dao != null ? dao.id : 0;
        }

        /// <summary>
        /// 获取同步日志（支持长轮询）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasLogFileDto>> GetLogAsync(GetLogRequest request)
        {
            var token = _JwtHolder.GetToken();

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null || terminalDao.IsExpired())
            {
                return null;
            }

            // 长轮询等待时长，最多 30 秒
            var wait = request.wait;
            if (wait < 0)
            {
                wait = 0;
            }
            if (wait > 30)
            {
                wait = 30;
            }
            var deadline = DateTime.Now.AddSeconds(wait);

            var response = await QueryLogAsync(terminalDao, request);
            while (wait > 0 && DateTime.Now < deadline &&
                (response.Items == null || response.Items.Count < 1))
            {
                // 无新日志时挂起，每秒重查一次数据库
                await Task.Delay(1000);
                response = await QueryLogAsync(terminalDao, request);
            }

            foreach (var item in response.Items)
            {
                item.path = GetClientPath(terminalDao, item.path);
                item.src = GetClientPath(terminalDao, item.src);
            }
            return response;
        }

        /// <summary>
        /// 查询同步日志
        /// 如果指定目录ID，则按ID查询，如果未指定，则查询所有
        /// </summary>
        private async Task<ScmPageResultDto<NasLogFileDto>> QueryLogAsync(ScmUrTerminalDao terminalDao, GetLogRequest request)
        {
            return await _SqlClient.Queryable<SyncLogFolderDao, SyncLogFileDao>((a, b) => a.log_id == b.id)
                .Where((a, b) => a.user_id == terminalDao.user_id &&
                    //a.terminal_id == terminalDao.id &&
                    a.folder_id == request.folder_id &&
                    a.row_status == Enums.ScmRowStatusEnum.Enabled &&
                    a.id > request.id)
                //.WhereIF(ids != null && ids.Count > 0, (a, b) => ids.Contains(a.folder_id))
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select((a, b) => new NasLogFileDto
                {
                    id = a.id,
                    terminal_id = b.terminal_id,
                    folder_id = b.folder_id,
                    res_id = b.res_id,
                    dir_id = b.dir_id,
                    type = b.type,
                    name = b.name,
                    path = b.path,
                    hash = b.hash,
                    size = b.size,
                    modify_time = b.modify_time,
                    opt = b.opt,
                    dir = b.dir,
                    src = b.src
                })
                .ToPageAsyncV2(request.page, request.limit);
        }

        /// <summary>
        /// 获取目录列表（根据上级目录）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasResFileDto>> GetDirAsync(GetDirRequest request)
        {
            var token = _JwtHolder.GetToken();

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null || terminalDao.IsExpired())
            {
                return null;
            }

            var byPath = request.by_path;// !string.IsNullOrEmpty(request.path);

            var response = await _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.user_id == terminalDao.user_id &&
                    a.type == ScmFileTypeEnum.Dir &&
                    a.row_status == Enums.ScmRowStatusEnum.Enabled &&
                    a.is_delete == ScmBoolEnum.False)
                .WhereIF(byPath, a => a.path == request.path)
                .WhereIF(!byPath, a => a.dir_id == request.dir_id)
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasResFileDto>()
                .ToPageAsyncV2(request.page, request.limit);

            foreach (var item in response.Items)
            {
                item.path = GetClientPath(terminalDao, item.path);
            }
            return response;
        }

        /// <summary>
        /// 获取文档列表（根据上级目录）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasResFileDto>> GetDocAsync(GetDocRequest request)
        {
            var token = _JwtHolder.GetToken();

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null || terminalDao.IsExpired())
            {
                return null;
            }

            var byPath = request.by_path;// !string.IsNullOrEmpty(request.path);

            var response = await _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.user_id == terminalDao.user_id &&
                    a.type == ScmFileTypeEnum.Doc &&
                    a.row_status == Enums.ScmRowStatusEnum.Enabled &&
                    a.is_delete == ScmBoolEnum.False)
                .WhereIF(byPath, a => a.path == request.path)
                .WhereIF(!byPath, a => a.dir_id == request.dir_id)
                .WhereIF(request.kind != ScmFileKindEnum.None, a => a.kind == request.kind)
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasResFileDto>()
                .ToPageAsyncV2(request.page, request.limit);

            foreach (var item in response.Items)
            {
                item.path = GetClientPath(terminalDao, item.path);
            }
            return response;
        }

        /// <summary>
        /// 获取文件列表（根据上级目录）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasResFileDto>> GetFileAsync(ListFileRequest request)
        {
            var token = _JwtHolder.GetToken();

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null || terminalDao.IsExpired())
            {
                return null;
            }

            var byPath = request.by_path;// !string.IsNullOrEmpty(request.path);

            // 私密目录（含子目录）需校验私密令牌
            //await CheckSecretAsync(terminalDao, request.dir_id, request.path, byPath);

            var response = await _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.user_id == terminalDao.user_id &&
                    a.is_delete == ScmBoolEnum.False &&
                    a.row_status == Enums.ScmRowStatusEnum.Enabled)
                .WhereIF(byPath, a => a.path == request.path)
                .WhereIF(!byPath, a => a.dir_id == request.dir_id)
                .OrderBy(a => a.type, OrderByType.Asc)
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasResFileDto>()
                .ToPageAsyncV2(request.page, request.limit);

            foreach (var item in response.Items)
            {
                item.path = GetClientPath(terminalDao, item.path);
            }
            return response;
        }

        /// <summary>
        /// 上传同步日志
        /// 根据上传的摘要进行处理，并返回处理结果
        /// 此方法仅接收Create的文件操作
        /// </summary>
        /// <param name="dto"></param>
        /// <returns></returns>
        public async Task<SyncResult> PostHashAsync(NasLogFileDto dto)
        {
            var tag = "PostHash";
            var token = _JwtHolder.GetToken();

            if (dto == null)
            {
                LogUtils.Error(tag, "上传对象为空！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_01, "上传对象为空！");
            }

            if (dto.type != ScmFileTypeEnum.Doc)
            {
                return SyncResult.Failure(SyncResult.RESULT_CODE_01, "上传对象错误！");
            }

            LogUtils.Info(tag, "上传同步日志", dto.ToJsonString());

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null)
            {
                LogUtils.Error(tag, "终端信息异常！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_02, "终端信息异常！");
            }

            if (terminalDao.IsExpired())
            {
                LogUtils.Error(tag, "终端授权异常！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_02, "终端授权异常！");
            }

            var folderDao = GetCfgFolderDaoById(dto.folder_id);
            if (folderDao == null)
            {
                LogUtils.Error(tag, "目录信息异常！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_03, "目录信息异常！");
            }

            dto.path = folderDao.GetStoragePath(dto.path);
            dto.src = folderDao.GetStoragePath(dto.src);

            var result = new SyncResult();
            //if (dto.opt == NasOptEnums.Delete)
            //{
            //    DoDeleteFile(terminalDao, dto, result);
            //    return result;
            //}

            if (dto.opt == NasOptEnums.Create)
            {
                await DoCreateDocByHash(terminalDao, dto, result);
                return result;
            }

            //if (dto.opt == NasOptEnums.Rename)
            //{
            //    await DoRenameFile(terminalDao, dto, result);
            //    return result;
            //}

            //if (dto.opt == NasOptEnums.Move)
            //{
            //    await DoMoveFile(terminalDao, dto, result);
            //    return result;
            //}

            //if (dto.opt == NasOptEnums.Copy)
            //{
            //    await DoCopyFile(terminalDao, dto, result);
            //    return result;
            //}

            if (dto.opt == NasOptEnums.Change)
            {
                await DoChangeDocByHash(terminalDao, dto, result);
                return result;
            }

            LogUtils.Error(tag, "不支持的操作：" + dto.opt);
            result.SetFailure(SyncResult.RESULT_CODE_04, "不支持的操作：" + dto.opt);
            return result;
        }

        /// <summary>
        /// 上传同步日志
        /// 根据上传的文件进行处理，并返回处理结果
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="terminalId"></param>
        /// <param name="accessToken"></param>
        /// <returns></returns>
        public async Task<SyncResult> PostFileAsync(NasLogFileDto dto)
        {
            var tag = "PostFile";
            var token = _JwtHolder.GetToken();

            if (dto == null)
            {
                LogUtils.Error(tag, "上传对象为空！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_01, "上传对象为空！");
            }

            LogUtils.Info(tag, "上传同步日志", dto.ToJsonString());

            var terminalDao = _ResHolder.GetRes<ScmUrTerminalDao>(token.terminal_id);
            if (terminalDao == null)
            {
                LogUtils.Error(tag, "终端信息异常！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_02, "终端信息异常！");
            }
            if (terminalDao.IsExpired())
            {
                LogUtils.Error(tag, "终端授权异常！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_02, "终端授权异常！");
            }

            var folderDao = GetCfgFolderDaoById(dto.folder_id);
            if (folderDao == null)
            {
                LogUtils.Error(tag, "目录信息异常！");
                return SyncResult.Failure(SyncResult.RESULT_CODE_03, "目录信息异常！");
            }

            dto.path = folderDao.GetStoragePath(dto.path);
            //dto.src = folderDao.GetStoragePath(dto.src);

            var result = new SyncResult();
            if (dto.opt == NasOptEnums.Delete)
            {
                DoDeleteFile(terminalDao, dto, result);
                return result;
            }

            if (dto.opt == NasOptEnums.Create)
            {
                await DoCreateFile(terminalDao, dto, result);
                return result;
            }

            if (dto.opt == NasOptEnums.Rename)
            {
                await DoRenameFile(terminalDao, dto, result);
                return result;
            }

            if (dto.opt == NasOptEnums.Move)
            {
                await DoMoveFile(terminalDao, dto, result);
                return result;
            }

            if (dto.opt == NasOptEnums.Copy)
            {
                await DoCopyFile(terminalDao, dto, result);
                return result;
            }

            if (dto.opt == NasOptEnums.Change)
            {
                await DoChangeFile(terminalDao, dto, result);
                return result;
            }

            LogUtils.Error(tag, "不支持的操作：" + dto.opt);
            result.SetFailure(SyncResult.RESULT_CODE_04, "不支持的操作：" + dto.opt);
            return result;
        }
        #endregion

        #region 文件上传
        #region 删除文件
        private const string TAG_DELETE_FILE = "删除文件";

        /// <summary>
        /// 删除文件
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private bool DoDeleteFile(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_DELETE_FILE, "删除文件", dto.path);

            if (dto == null)
            {
                return false;
            }

            if (dto.type == ScmFileTypeEnum.Dir)
            {
                return DoDeleteDir(token, dto, result);
            }

            if (dto.type == ScmFileTypeEnum.Doc)
            {
                return DoDeleteDoc(token, dto, result);
            }

            LogUtils.Error(TAG_DELETE_FILE, "未知的文件类型：" + dto.type);
            result.SetFailure("未知的文件类型：" + dto.type);
            return false;
        }

        /// <summary>
        /// 删除文档
        /// 如果没有数据记录，则不做任何操作，仅删除有数据记录的目录
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private bool DoDeleteDoc(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_DELETE_FILE, "删除文档", dto.path);

            var folderDao = GetCfgFolderDaoById(dto.folder_id);
            if (folderDao == null)
            {
                LogUtils.Error(TAG_DELETE_FILE, "目录信息异常！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var parentDao = GetDirDaoByPath(token, NasUtils.GetParentPath(dto.path), parentList);
            var docDao = GetDocDaoByPath(token.user_id, dto.path);

            var resId = 0L;
            var ver = 0L;
            var dirId = 0L;
            if (docDao != null)
            {
                var dstFile = GetNativePath(token, dto.path);
                var isDelete = false;
                if (folderDao.dss == NasDssEnum.Remove)
                {
                    isDelete = false;
                    var trashPath = GetTrashPath(token, docDao);
                    FileUtils.MoveDoc(dstFile, trashPath, true);
                    LogUtils.Debug(TAG_DELETE_FILE, $"逻辑删除文档：{dstFile} -> {trashPath}");
                }
                else if (folderDao.dss == NasDssEnum.Delete)
                {
                    isDelete = true;
                    FileUtils.DeleteDoc(dstFile);
                    LogUtils.Debug(TAG_DELETE_FILE, $"物理删除文档：{dstFile}");
                }

                DoDeleteDocDao(docDao, isDelete);
                resId = docDao.id;
                ver = docDao.ver;
                dirId = docDao.dir_id;
            }

            AddLogFileByDto(token, dto, resId, dirId, parentList);

            LogUtils.Info(TAG_DELETE_FILE, "文档删除完成", dto.path);
            result.SetSuccess(resId, ver);

            //// 发送文件删除消息
            //var message = new NasMessage
            //{
            //    Type = NasMessageType.FileOperation,
            //    Title = "文件删除",
            //    Content = $"文件 {dto.name} 已删除",
            //    Path = dto.path
            //};
            //_MessageService.SendMessage(token.user_id, message).Wait();

            return true;
        }

        /// <summary>
        /// 删除文档数据
        /// </summary>
        /// <param name="dao"></param>
        /// <param name="isDelete">是否物理删除记录：true删除记录,false更新删除标记</param>
        private void DoDeleteDocDao(SyncResFileDao dao, bool isDelete)
        {
            if (isDelete)
            {
                _SqlClient.Deleteable(dao).ExecuteCommand();
            }
            else
            {
                dao.s_delete = ScmBoolEnum.True;
                dao.is_delete = ScmBoolEnum.True;
                _SqlClient.Updateable(dao).ExecuteCommand();
            }
        }

        /// <summary>
        /// 删除目录
        /// 如果没有数据记录，则不做任何操作，仅删除有数据记录的目录
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private bool DoDeleteDir(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_DELETE_FILE, "删除目录", dto.path);

            var folderDao = GetCfgFolderDaoById(dto.folder_id);
            if (folderDao == null)
            {
                LogUtils.Error(TAG_DELETE_FILE, "目录信息异常！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var dirDao = GetDirDaoByPath(token, dto.path, parentList);

            var resId = 0L;
            var dirId = 0L;
            var ver = 0L;
            if (dirDao != null)
            {
                var dstFile = GetNativePath(token, dto.path);
                var isDelete = false;
                if (folderDao.dss == NasDssEnum.Remove)
                {
                    isDelete = false;
                    var trashPath = GetTrashPath(token, dirDao);
                    FileUtils.MoveDir(dstFile, trashPath, true);
                    LogUtils.Debug(TAG_DELETE_FILE, $"逻辑删除目录：{dstFile} -> {trashPath}");
                }
                else if (folderDao.dss == NasDssEnum.Delete)
                {
                    isDelete = true;
                    FileUtils.DeleteDir(dstFile);
                    LogUtils.Debug(TAG_DELETE_FILE, $"物理删除目录：{dstFile}");
                }

                // 文件较多时，需要开始事务
                _SqlClient.Ado.BeginTran();
                DoDeleteDirDao(dirDao, isDelete);
                _SqlClient.Ado.CommitTran();

                resId = dirDao.id;
                dirId = dirDao.dir_id;
                ver = dirDao.ver;
            }

            AddLogFileByDto(token, dto, resId, dirId, parentList);

            LogUtils.Info(TAG_DELETE_FILE, "目录删除完成", dto.path);
            result.SetSuccess(resId, ver);
            return true;
        }

        /// <summary>
        /// 删除目录数据
        /// </summary>
        /// <param name="dao"></param>
        private void DoDeleteDirDao(SyncResFileDao dao, bool isDelete)
        {
            DoDeleteDirSubDao(dao, isDelete);

            if (isDelete)
            {
                //_SqlClient.Deleteable(dao).ToSql();
                _SqlClient.Deleteable(dao).ExecuteCommand();
            }
            else
            {
                dao.s_delete = ScmBoolEnum.True;
                dao.is_delete = ScmBoolEnum.True;
                _SqlClient.Updateable(dao).ExecuteCommand();
            }
        }

        /// <summary>
        /// 级联删除目录数据（子级）
        /// </summary>
        /// <param name="parent"></param>
        /// <param name="isDelete"></param>
        private void DoDeleteDirSubDao(SyncResFileDao parent, bool isDelete)
        {
            var dirList = _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.type == ScmFileTypeEnum.Dir && a.dir_id == parent.id)
                .ToList();
            foreach (var dir in dirList)
            {
                DoDeleteDirSubDao(dir, isDelete);
            }

            if (isDelete)
            {
                _SqlClient.Deleteable<SyncResFileDao>()
                    .Where(a => a.dir_id == parent.id)
                    .ExecuteCommand();
            }
            else
            {
                _SqlClient.Updateable<SyncResFileDao>()
                    .SetColumns(a => a.p_delete == ScmBoolEnum.True)
                    .SetColumns(a => a.is_delete == ScmBoolEnum.True)
                    .Where(a => a.dir_id == parent.id)
                    .ExecuteCommand();
            }
        }
        #endregion

        #region 创建文件
        private const string TAG_CREATE_FILE = "创建文件";

        /// <summary>
        /// 创建文件
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoCreateFile(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CREATE_FILE, "文件路径", dto.path);

            if (dto.type == ScmFileTypeEnum.Dir)
            {
                return await DoCreateDir(token, dto, result);
            }

            if (dto.type == ScmFileTypeEnum.Doc)
            {
                return await DoCreateDoc(token, dto, result);
            }

            LogUtils.Error(TAG_CREATE_FILE, "未知的文件类型：" + dto.type);
            result.SetFailure("未知的文件类型：" + dto.type);
            return false;
        }

        /// <summary>
        /// 创建目录
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoCreateDir(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CREATE_FILE, "创建目录", dto.path);

            var path = GetNativePath(token, dto.path);
            LogUtils.Debug(TAG_CREATE_FILE, "目录物理路径", path);
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }

            var parentList = new List<SyncResFileDao>();
            var dirDao = CreateRecursiveDirDao(token, dto.path, parentList);

            AddLogFileByDto(token, dto, dirDao.id, dirDao.dir_id, parentList);

            LogUtils.Info(TAG_CREATE_FILE, "目录创建完成", dto.path);
            result.SetSuccess(dirDao.id, dirDao.ver);

            // 发送目录创建消息
            //await _MessageService.SendFolderChange(token.user_id, dto.path, NasFolderChangeType.Created);

            return true;
        }

        /// <summary>
        /// 创建文档
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoCreateDoc(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CREATE_FILE, "创建文档", dto.path);

            if (string.IsNullOrEmpty(dto.src))
            {
                LogUtils.Error(TAG_CREATE_FILE, "上传文档来源路径为空", dto.src);
                result.SetFailure(SyncResult.RESULT_CODE_11, "上传文档来源路径为空！");
                return false;
            }

            var tmpFile = _EnvConfig.GetTempPath(dto.src);
            if (!FileUtils.ExistsDoc(tmpFile))
            {
                LogUtils.Error(TAG_CREATE_FILE, "上传文档不存在", tmpFile);
                result.SetFailure(SyncResult.RESULT_CODE_12, $"上传文档不存在！");
                return false;
            }

            var dstFile = GetNativePath(token, dto.path);
            if (!FileUtils.MoveDoc(tmpFile, dstFile, true))
            {
                LogUtils.Error(TAG_CREATE_FILE, "上传文档移动异常！");
                SyncResult.Failure(SyncResult.RESULT_CODE_13, "上传文档移动异常！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var dirDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var docDao = AddCreateFile(token, dto, dirDao.id);

            AddLogFileByDto(token, dto, docDao.id, dirDao.id, parentList);

            LogUtils.Info(TAG_CREATE_FILE, "文档创建完成", dto.path);
            result.SetSuccess(docDao.id, docDao.ver);

            // 发送文件创建消息
            //var message = new NasMessage
            //{
            //    Type = NasMessageType.FileOperation,
            //    Title = "文件创建",
            //    Content = $"文件 {dto.name} 已创建",
            //    Path = dto.path
            //};
            //await _MessageService.SendMessage(token.user_id, message);

            // 执行图像文件分析
            TryAnalyzeImageAsync(token, docDao, NasOptEnums.Create);

            return true;
        }

        private SyncResFileDao AddCreateFile(ScmUrTerminalDao token, NasLogFileDto logDto, long dirId)
        {
            var resDao = GetResFileDaoByPath(token.user_id, logDto.path, logDto.type);
            if (resDao == null)
            {
                resDao = logDto.Adapt<SyncResFileDao>();
                resDao.user_id = token.user_id;
                resDao.dir_id = dirId;
                resDao.PrepareCreate(token.user_id);

                _SqlClient.Insertable(resDao).ExecuteCommand();
            }
            else
            {
                resDao.size = logDto.size;
                resDao.modify_time = logDto.modify_time;
                resDao.PrepareUpdate(token.user_id);
                _SqlClient.Updateable(resDao).ExecuteCommand();
            }
            return resDao;
        }
        #endregion

        #region 移动文件
        private const string TAG_MOVE_FILE = "移动文件";

        /// <summary>
        /// 移动文件
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoMoveFile(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_MOVE_FILE, $"移动文件", $"{dto.src} -> {dto.path}");

            if (dto == null)
            {
                return false;
            }

            if (dto.type == ScmFileTypeEnum.Dir)
            {
                return await DoMoveDir(token, dto, result);
            }

            if (dto.type == ScmFileTypeEnum.Doc)
            {
                return await DoMoveDoc(token, dto, result);
            }

            LogUtils.Error(TAG_MOVE_FILE, "未知的文件类型：" + dto.type);
            result.SetFailure("未知的文件类型：" + dto.type);
            return false;
        }

        /// <summary>
        /// 移动目录
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoMoveDir(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_MOVE_FILE, "移动目录", dto.path);

            var srcDir = GetNativePath(token, dto.src);
            if (!FileUtils.ExistsDir(srcDir))
            {
                LogUtils.Error(TAG_MOVE_FILE, "来源目录不存在", srcDir);
                result.SetFailure($"来源目录 {dto.src} 不存在！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);
            var dstDao = GetDirDaoByPath(token.user_id, dto.path);
            if (dstDao != null)
            {
                DeleteResFileDao(token, dstDao);
            }

            var srcDao = GetDirDaoByPath(token.user_id, dto.src);
            if (srcDao != null)
            {
                UpdateResDirDao(srcDao, token, dto.name, dto.path, parentDao.id);
            }
            else
            {
                srcDao = AddResDirDao(token, dto, parentDao.id);
            }

            var dstDir = GetNativePath(token, dto.path);
            DoMoveDirRecursive(token, srcDao, srcDir, dto.src, dstDir, dto.path);

            AddLogFileByDto(token, dto, srcDao.id, srcDao.dir_id, parentList);

            LogUtils.Info(TAG_MOVE_FILE, "目录移动完成", dto.path);
            result.SetSuccess(srcDao.id, srcDao.ver);
            return true;
        }

        /// <summary>
        /// 目录级联移动
        /// </summary>
        /// <param name="token"></param>
        /// <param name="parentDao"></param>
        /// <param name="srcDir"></param>
        /// <param name="srcPath"></param>
        /// <param name="dstDir"></param>
        /// <param name="dstPath"></param>
        /// <returns></returns>
        private bool DoMoveDirRecursive(ScmUrTerminalDao token, SyncResFileDao parentDao, string srcDir, string srcPath, string dstDir, string dstPath)
        {
            if (!Directory.Exists(dstDir))
            {
                Directory.CreateDirectory(dstDir);
            }

            var dirList = Directory.GetDirectories(srcDir);
            foreach (var dir in dirList)
            {
                var name = FileUtils.GetFileName(dir);
                var dstUri = dstPath + NasEnv.WebSeparator + name;

                // 若目标存在，则删除
                var dstDao = GetDirDaoByPath(token.user_id, dstUri);
                if (dstDao != null)
                {
                    DeleteResFileDao(token, dstDao);
                }

                var srcUri = srcPath + NasEnv.WebSeparator + name;
                var dirDao = GetDirDaoByPath(token.user_id, srcUri);
                if (dirDao != null)
                {
                    UpdateResDirDao(dirDao, token, name, dstUri, parentDao.id);
                }
                else
                {
                    dirDao = AddResDirDao(token, parentDao.id, name, dstUri);
                }

                var dstFile = Path.Combine(dstDir, name);
                if (!Directory.Exists(dstFile))
                {
                    Directory.CreateDirectory(dstFile);
                }

                DoMoveDirRecursive(token, dirDao, dir, srcUri, dstFile, dstUri);
            }

            var docList = Directory.GetFiles(srcDir);
            foreach (var doc in docList)
            {
                var name = FileUtils.GetFileName(doc);
                var dstUri = dstPath + NasEnv.WebSeparator + name;

                // 若目标存在，则删除
                var dstDao = GetDocDaoByPath(token.user_id, dstUri);
                if (dstDao != null)
                {
                    DeleteResFileDao(token, dstDao);
                }

                var srcUri = srcPath + NasEnv.WebSeparator + name;
                var docDao = GetDocDaoByPath(token.user_id, srcUri);
                if (docDao != null)
                {
                    var kind = GetFileKind(name);
                    UpdateResFileDao(docDao, token, name, dstUri, kind, parentDao.id);
                }
                else
                {
                    var hash = FileUtils.Sha(doc);
                    var info = new FileInfo(doc);
                    var time = TimeUtils.GetUnixTime(info.LastAccessTimeUtc);
                    docDao = AddResDocDao(token, parentDao.id, dstUri, name, hash, info.Length, time);
                }

                var dstFile = Path.Combine(dstDir, name);
                File.Move(doc, dstFile, true);
            }

            Directory.Delete(srcDir, true);

            return true;
        }

        /// <summary>
        /// 移动文档
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoMoveDoc(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_MOVE_FILE, $"移动文档", $"{dto.src} -> {dto.path}");

            var srcFile = GetNativePath(token, dto.src);
            if (!FileUtils.ExistsDoc(srcFile))
            {
                LogUtils.Error(TAG_MOVE_FILE, "来源文档不存在", srcFile);
                result.SetFailure($"来源文档 {dto.src} 不存在！");
                return false;
            }

            var dstFile = GetNativePath(token, dto.path);
            FileUtils.MoveDoc(srcFile, dstFile, true);

            var dstDao = GetDocDaoByPath(token.user_id, dto.path);
            if (dstDao != null)
            {
                DeleteResFileDao(token, dstDao);
            }

            // 创建父级目录
            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var srcDao = GetDocDaoByPath(token.user_id, dto.src);
            if (srcDao != null)
            {
                UpdateResFileDao(srcDao, token, dto.name, dto.path, dto.kind, parentDao.id);
            }
            else
            {
                srcDao = AddResFileByDto(token, dto, parentDao.id);
            }

            AddLogFileByDto(token, dto, srcDao.id, srcDao.dir_id, parentList);

            LogUtils.Info(TAG_MOVE_FILE, "文档移动完成", dto.path);
            result.SetSuccess(srcDao.id, srcDao.ver);
            return true;
        }
        #endregion

        #region 复件文件
        private const string TAG_COPY_FILE = "复制文件";

        /// <summary>
        /// 复件文件
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoCopyFile(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_COPY_FILE, $"复制文件", $"{dto.src} -> {dto.path}");

            if (dto == null)
            {
                return false;
            }

            if (dto.type == ScmFileTypeEnum.Dir)
            {
                return await DoCopyDir(token, dto, result);
            }

            if (dto.type == ScmFileTypeEnum.Doc)
            {
                return await DoCopyDoc(token, dto, result);
            }

            LogUtils.Error(TAG_COPY_FILE, "未知的文件类型：" + dto.type);
            result.SetFailure("未知的文件类型：" + dto.type);
            return false;
        }

        /// <summary>
        /// 复件目录
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoCopyDir(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_COPY_FILE, $"复制目录", $"{dto.src} -> {dto.path}");

            var srcPath = GetNativePath(token, dto.src);
            if (!FileUtils.ExistsDir(srcPath))
            {
                LogUtils.Error(TAG_COPY_FILE, "来源目录不存在", srcPath);
                result.SetFailure($"来源目录 {dto.src} 不存在！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var dstDao = GetDirDaoByPath(token.user_id, dto.path);
            if (dstDao != null)
            {
                UpdateResDirDao(dstDao, token, dto.name, dto.path, parentDao.id);
            }
            else
            {
                dstDao = AddResDirDao(token, dto, parentDao.id);
            }

            var dstDir = GetNativePath(token, dto.path);
            DoCopyDirRecursive(token, dstDao, srcPath, dto.src, dstDir, dto.path);

            AddLogFileByDto(token, dto, dstDao.id, dstDao.dir_id, parentList);

            LogUtils.Info(TAG_COPY_FILE, "目录复制完成", dto.path);
            result.SetSuccess(dstDao.id, dstDao.ver);
            return true;
        }

        /// <summary>
        /// 目录级联复制
        /// </summary>
        /// <param name="token"></param>
        /// <param name="parentDao"></param>
        /// <param name="srcDir"></param>
        /// <param name="srcPath"></param>
        /// <param name="dstDir"></param>
        /// <param name="dstPath"></param>
        /// <returns></returns>
        private bool DoCopyDirRecursive(ScmUrTerminalDao token, SyncResFileDao parentDao, string srcDir, string srcPath, string dstDir, string dstPath)
        {
            if (!Directory.Exists(dstDir))
            {
                Directory.CreateDirectory(dstDir);
            }

            var dirList = Directory.GetDirectories(srcDir);
            foreach (var dir in dirList)
            {
                var name = FileUtils.GetFileName(dir);
                var dstUri = dstPath + NasEnv.WebSeparator + name;

                // 若目标存在，则删除
                var dstDao = GetDirDaoByPath(token.user_id, dstUri);
                if (dstDao != null)
                {
                    UpdateResDirDao(dstDao, token, name, dstUri, parentDao.id);
                }
                else
                {
                    dstDao = AddResDirDao(token, parentDao.id, name, dstUri);
                }

                var dstFile = Path.Combine(dstDir, name);
                if (!Directory.Exists(dstFile))
                {
                    Directory.CreateDirectory(dstFile);
                }

                var srcUri = srcPath + NasEnv.WebSeparator + name;
                DoCopyDirRecursive(token, dstDao, dir, srcUri, dstFile, dstUri);
            }

            var docList = Directory.GetFiles(srcDir);
            foreach (var doc in docList)
            {
                var name = FileUtils.GetFileName(doc);
                var dstUri = dstPath + NasEnv.WebSeparator + name;

                var dstDao = GetDocDaoByPath(token.user_id, dstUri);
                if (dstDao != null)
                {
                    var kind = GetFileKind(name);
                    UpdateResFileDao(dstDao, token, name, dstUri, kind, parentDao.id);
                }
                else
                {
                    var hash = FileUtils.Sha(doc);
                    var info = new FileInfo(doc);
                    var time = TimeUtils.GetUnixTime(info.LastAccessTimeUtc);
                    dstDao = AddResDocDao(token, parentDao.id, name, dstUri, hash, info.Length, time);
                }

                var dstFile = Path.Combine(dstDir, name);
                File.Copy(doc, dstFile, true);
            }

            return true;
        }

        /// <summary>
        /// 复制文档
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoCopyDoc(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_COPY_FILE, "复制文档", $"{dto.src} -> {dto.path}");

            var srcFile = GetNativePath(token, dto.src);
            if (!FileUtils.ExistsDoc(srcFile))
            {
                LogUtils.Error(TAG_COPY_FILE, "来源文档不存在", srcFile);
                result.SetFailure($"来源文档 {dto.src} 不存在！");
                return false;
            }

            var dstFile = GetNativePath(token, dto.path);
            FileUtils.CopyDoc(srcFile, dstFile, true);

            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var dstDao = GetDocDaoByPath(token.user_id, dto.path);
            if (dstDao != null)
            {
                dstDao.dir_id = parentDao.id;
                dstDao.name = dto.name;
                dstDao.path = dto.path;
                dstDao.hash = dto.hash;
                dstDao.size = dto.size;
                UpdateResFileDao(token, dstDao);
            }
            else
            {
                // 追加文档记录
                dstDao = AddResFileByDto(token, dto, parentDao.id);
            }

            AddLogFileByDto(token, dto, dstDao.id, parentDao.id, parentList);

            LogUtils.Info(TAG_COPY_FILE, "文档复制完成", dto.path);
            result.SetSuccess(dstDao.id, dstDao.ver);
            return true;
        }
        #endregion

        #region 更名文件
        private const string TAG_RENAME_FILE = "更名文件";

        /// <summary>
        /// 更名文件
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoRenameFile(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_RENAME_FILE, "更名文件", $"{dto.src} -> {dto.path}");

            if (dto == null)
            {
                return false;
            }

            if (dto.type == ScmFileTypeEnum.Dir)
            {
                return await DoRenameDir(token, dto, result);
            }

            if (dto.type == ScmFileTypeEnum.Doc)
            {
                return await DoRenameDoc(token, dto, result);
            }

            LogUtils.Error(TAG_RENAME_FILE, "未知的文件类型：" + dto.type);
            result.SetFailure("未知的文件类型：" + dto.type);
            return false;
        }

        /// <summary>
        /// 更名目录
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoRenameDir(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_RENAME_FILE, "更名目录", $"{dto.src} -> {dto.path}");

            var srcDir = GetNativePath(token, dto.src);
            if (!FileUtils.ExistsDir(srcDir))
            {
                LogUtils.Error(TAG_RENAME_FILE, "来源目录不存在", srcDir);
                result.SetFailure($"来源目录 {dto.src} 不存在！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var dstDao = GetDirDaoByPath(token.user_id, dto.path);
            if (dstDao != null)
            {
                DeleteResFileDao(token, dstDao);
            }

            var srcDao = GetDirDaoByPath(token.user_id, dto.src);
            if (srcDao != null)
            {
                UpdateResDirDao(srcDao, token, dto.name, dto.path, parentDao.id);
            }
            else
            {
                srcDao = AddResDirDao(token, dto, parentDao.id);
            }

            var dstDir = GetNativePath(token, dto.path);
            DoMoveDirRecursive(token, srcDao, srcDir, dto.src, dstDir, dto.path);

            AddLogFileByDto(token, dto, srcDao.id, srcDao.dir_id, parentList);

            LogUtils.Info(TAG_RENAME_FILE, "目录更名完成", dto.path);
            result.SetSuccess(srcDao.id, srcDao.ver);
            return true;
        }

        /// <summary>
        /// 移动文档
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoRenameDoc(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_RENAME_FILE, "更名文档", $"{dto.src} -> {dto.path}");

            var srcFile = GetNativePath(token, dto.src);
            if (!FileUtils.ExistsDoc(srcFile))
            {
                LogUtils.Error(TAG_RENAME_FILE, "来源文档不存在", srcFile);
                result.SetFailure($"来源文档 {dto.src} 不存在！");
                return false;
            }

            var dstFile = GetNativePath(token, dto.path);
            FileUtils.MoveDoc(srcFile, dstFile, true);

            var parentList = new List<SyncResFileDao>();
            var paretnDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var dstDao = GetDocDaoByPath(token.user_id, dto.path);
            if (dstDao != null)
            {
                DeleteResFileDao(token, dstDao);
            }

            var srcDao = GetDocDaoByPath(token.user_id, dto.src);
            if (srcDao != null)
            {
                UpdateResFileDao(srcDao, token, dto.name, dto.path, dto.kind, paretnDao.id);
            }
            else
            {
                // 追加文档记录
                srcDao = AddResFileByDto(token, dto, paretnDao.id);
            }

            AddLogFileByDto(token, dto, srcDao.id, paretnDao.id, parentList);

            LogUtils.Info(TAG_RENAME_FILE, "文档更名完成", dto.path);
            result.SetSuccess(srcDao.id, srcDao.ver);
            return true;
        }
        #endregion

        #region 更新文件
        private const string TAG_CHANGE_FILE = "更新文件";

        /// <summary>
        /// 更新文件
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoChangeFile(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CHANGE_FILE, "更新文件", dto.path);

            if (dto.type == ScmFileTypeEnum.Dir)
            {
                return await DoChangeDir(token, dto, result);
            }

            if (dto.type == ScmFileTypeEnum.Doc)
            {
                return await DoChangeDoc(token, dto, result);
            }

            LogUtils.Error(TAG_CHANGE_FILE, "未知的文件类型：" + dto.type);
            result.SetFailure("未知的文件类型：" + dto.type);
            return false;
        }

        /// <summary>
        /// 更新文档
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoChangeDoc(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CHANGE_FILE, "更新文档", dto.path);

            if (string.IsNullOrEmpty(dto.src))
            {
                LogUtils.Error(TAG_CHANGE_FILE, "上传文档来源路径为空", dto.src);
                result.SetFailure(SyncResult.RESULT_CODE_11, "上传文档来源路径为空！");
                return false;
            }

            var tmpFile = _EnvConfig.GetTempPath(dto.src);
            if (!FileUtils.ExistsDoc(tmpFile))
            {
                LogUtils.Error(TAG_CHANGE_FILE, "上传文档不存在", tmpFile);
                result.SetFailure(SyncResult.RESULT_CODE_12, $"上传文档不存在！");
                return false;
            }

            var dstFile = GetNativePath(token, dto.path);
            var dstDir = FileUtils.GetDir(dstFile);
            FileUtils.CreateDir(dstDir);

            if (!FileUtils.MoveDoc(tmpFile, dstFile, true))
            {
                LogUtils.Error(TAG_CHANGE_FILE, "上传文档移动异常！");
                SyncResult.Failure(SyncResult.RESULT_CODE_13, "上传文档移动异常！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var docDao = GetDocDaoByPath(token.user_id, dto.path);
            if (docDao == null)
            {
                docDao = AddCreateFile(token, dto, parentDao.id);
            }
            else
            {
                docDao.hash = dto.hash;
                docDao.modify_time = dto.modify_time;
                docDao.size = dto.size;
                docDao.dir_id = parentDao.id;
                UpdateResFileDao(token, docDao);
            }

            AddLogFileByDto(token, dto, docDao.id, parentDao.id, parentList);

            TryAnalyzeImageAsync(token, docDao, NasOptEnums.Change);

            LogUtils.Info(TAG_CHANGE_FILE, "文档更新完成", dto.path);
            result.SetSuccess(docDao.id, docDao.ver);

            return true;
        }

        /// <summary>
        /// 更新目录
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoChangeDir(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CHANGE_FILE, "更新目录", dto.path);

            var tmpFile = GetNativePath(token, dto.path);
            if (!Directory.Exists(tmpFile))
            {
                Directory.CreateDirectory(tmpFile);
            }

            var parentList = new List<SyncResFileDao>();
            var dirDao = CreateRecursiveDirDao(token, dto.path, parentList);

            AddLogFileByDto(token, dto, dirDao.id, dirDao.dir_id, parentList);

            LogUtils.Info(TAG_CHANGE_FILE, "目录更新完成", dto.path);
            result.SetSuccess(dirDao.id, dirDao.ver);
            return true;
        }
        #endregion
        #endregion

        #region 摘要上传
        /// <summary>
        /// 创建文档（根据系统中已有摘要）
        /// </summary>
        /// <param name="dto"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private async Task<bool> DoCreateDocByHash(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CREATE_FILE, "创建文档", dto.path);

            if (string.IsNullOrEmpty(dto.hash))
            {
                LogUtils.Error(TAG_CREATE_FILE, "上传文档摘要为空", dto.hash);
                result.SetFailure(SyncResult.RESULT_CODE_21, "上传文档摘要为空！");
                return false;
            }

            //  此处只根据摘要检索所有的文档
            var srcDao = await GetFileDaoByHash(token, dto);
            if (srcDao == null)
            {
                result.SetFailure(SyncResult.RESULT_CODE_22, "摘要文档不存在！");
                return false;
            }

            var srcPath = dto.src;// 此处已经做了本地路径的转换
            var dstFile = GetNativePath(token, dto.path);
            if (!FileUtils.CopyDoc(srcPath, dstFile, true))
            {
                LogUtils.Error(TAG_CREATE_FILE, "上传文档复制异常！");
                SyncResult.Failure(SyncResult.RESULT_CODE_23, "上传文档复制异常！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var docDao = AddCreateFile(token, dto, parentDao.id);

            AddLogFileByDto(token, dto, docDao.id, parentDao.id, parentList);

            // 执行图像文件分析
            TryAnalyzeImageAsync(token, docDao, NasOptEnums.Create);

            LogUtils.Info(TAG_CREATE_FILE, "文档创建完成", dto.path);
            result.SetSuccess(docDao.id, docDao.ver);

            return true;
        }

        private async Task<bool> DoChangeDocByHash(ScmUrTerminalDao token, NasLogFileDto dto, SyncResult result)
        {
            LogUtils.Info(TAG_CHANGE_FILE, "更新文档", dto.path);

            if (string.IsNullOrEmpty(dto.hash))
            {
                LogUtils.Error(TAG_CHANGE_FILE, "上传文档摘要为空", dto.hash);
                result.SetFailure(SyncResult.RESULT_CODE_21, "上传文档摘要为空！");
                return false;
            }

            //  此处只根据摘要检索所有的文档
            var srcDao = await GetFileDaoByHash(token, dto);
            if (srcDao == null)
            {
                result.SetFailure(SyncResult.RESULT_CODE_22, "摘要文档不存在！");
                return false;
            }

            var srcPath = dto.src;// 此处已经做了本地路径的转换
            var dstFile = GetNativePath(token, dto.path);
            if (!FileUtils.CopyDoc(srcPath, dstFile, true))
            {
                LogUtils.Error(TAG_CHANGE_FILE, "上传文档复制异常！");
                SyncResult.Failure(SyncResult.RESULT_CODE_23, "上传文档复制异常！");
                return false;
            }

            var parentList = new List<SyncResFileDao>();
            var parentDao = CreateRecursiveDirDao(token, NasUtils.GetParentPath(dto.path), parentList);

            var docDao = GetDocDaoByPath(token.user_id, dto.path);
            if (docDao == null)
            {
                docDao = AddCreateFile(token, dto, parentDao.id);
            }
            else
            {
                docDao.hash = dto.hash;
                docDao.modify_time = dto.modify_time;
                docDao.size = dto.size;
                docDao.dir_id = parentDao.id;
                UpdateResFileDao(token, docDao);
            }

            AddLogFileByDto(token, dto, docDao.id, parentDao.id, parentList);

            TryAnalyzeImageAsync(token, docDao, NasOptEnums.Change);

            LogUtils.Info(TAG_CHANGE_FILE, "文档更新完成", dto.path);
            result.SetSuccess(docDao.id, docDao.ver);

            return true;
        }

        /// <summary>
        /// 查找指定Hash且排除指定res_id的记录
        /// </summary>
        /// <param name="token"></param>
        /// <param name="dto"></param>
        /// <returns></returns>
        private async Task<SyncResFileDao> GetFileDaoByHash(ScmUrTerminalDao token, NasLogFileDto dto)
        {
            var srcDaoList = await _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.hash == dto.hash && a.id != dto.res_id)
                .ToListAsync();
            if (srcDaoList.Count > 0)
            {
                foreach (var srcDao in srcDaoList)
                {
                    var path = srcDao.is_delete == ScmBoolEnum.True ? GetTrashPath(token, srcDao) : GetNativePath(token, srcDao.path);
                    if (File.Exists(path))
                    {
                        dto.src = path;
                        return srcDao;
                    }
                }
            }

            return null;
        }
        #endregion

        #region 公共方法
        /// <summary>
        /// 获取所有驱动列表
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        private List<SyncCfgFolderDao> ListFolderDao(long userId)
        {
            return _SqlClient.Queryable<SyncCfgFolderDao>()
                .Where(a => a.user_id == userId && a.row_status == ScmRowStatusEnum.Enabled)
                .ToList();
        }

        private SyncResFileDao GetResFileDaoByName(long userId, long dirId, string name, ScmFileTypeEnum type)
        {
            return _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.user_id == userId && a.dir_id == dirId && a.name == name && a.type == type && a.is_delete == ScmBoolEnum.False)
                .First();
        }

        private SyncResFileDao GetDirDaoByName(long userId, long dirId, string name)
        {
            return GetResFileDaoByName(userId, dirId, name, ScmFileTypeEnum.Dir);
        }

        /// <summary>
        /// 此方法将会重写，根据路径获取文件对象
        /// </summary>
        /// <param name="path">虚拟绝对路径</param>
        /// <returns></returns>
        private SyncResFileDao GetResFileDaoByPath(long userId, string path, ScmFileTypeEnum type)
        {
            return _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.user_id == userId && a.path == path && a.type == type && a.is_delete == ScmBoolEnum.False)
                .First();
        }

        /// <summary>
        /// 此方法将会重写
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        private SyncResFileDao GetDirDaoByPath(long userId, string path)
        {
            return GetResFileDaoByPath(userId, path, ScmFileTypeEnum.Dir);
        }

        /// <summary>
        /// 此方法将会重写
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        private SyncResFileDao GetDocDaoByPath(long userId, string path)
        {
            return GetResFileDaoByPath(userId, path, ScmFileTypeEnum.Doc);
        }

        private SyncResFileDao UpdateResDirDao(SyncResFileDao dao, ScmUrTerminalDao token, string name, string path, long dirId)
        {
            LogUtils.Debug("更新目录记录" + path);

            dao.name = name;
            dao.path = path;
            dao.kind = ScmFileKindEnum.None;
            dao.dir_id = dirId;
            dao.modify_time = TimeUtils.GetUnixTime();
            dao.PrepareUpdate(token.user_id);
            _SqlClient.Updateable(dao).ExecuteCommand();
            return dao;
        }

        private SyncResFileDao UpdateResFileDao(SyncResFileDao dao, ScmUrTerminalDao token, string name, string path, ScmFileKindEnum kind, long dirId)
        {
            LogUtils.Debug("更新文档记录" + path);

            dao.name = name;
            dao.path = path;
            dao.kind = kind;
            dao.dir_id = dirId;
            dao.PrepareUpdate(token.user_id);
            _SqlClient.Updateable(dao).ExecuteCommand();
            return dao;
        }

        private void UpdateResFileDao(ScmUrTerminalDao token, SyncResFileDao dao)
        {
            dao.PrepareUpdate(token.user_id);
            _SqlClient.Updateable(dao).ExecuteCommand();
        }

        private List<SyncResFileDao> ListResFileDaoByParent(long dirId, ScmFileTypeEnum type)
        {
            return _SqlClient.Queryable<SyncResFileDao>()
                .Where(a => a.dir_id == dirId && a.type == type)
                .ToList();
        }

        private List<SyncResFileDao> ListDirDaoByParent(long dirId)
        {
            return ListResFileDaoByParent(dirId, ScmFileTypeEnum.Dir);
        }

        private List<SyncResFileDao> ListDocDaoByParent(long dirId)
        {
            return ListResFileDaoByParent(dirId, ScmFileTypeEnum.Doc);
        }

        public long GetParentIdByPath(long userId, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return NasEnv.DEF_SERVER_DIR_ID;
            }

            path = path.TrimEnd(NasEnv.WebSeparator);
            if (string.IsNullOrEmpty(path))
            {
                return NasEnv.DEF_SERVER_DIR_ID;
            }

            var index = path.LastIndexOf(NasEnv.WebSeparator);
            if (index > 0)
            {
                path = path.Substring(0, index);
            }

            var dirDao = GetDirDaoByPath(userId, path);
            return dirDao != null ? dirDao.id : NasEnv.DEF_SERVER_DIR_ID;
        }

        /// <summary>
        /// 获取物理路径
        /// （服务端路径，不可与客户端方法相同）
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        private string GetNativePath(ScmUrTerminalDao token, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            if (path.StartsWith(NasEnv.VirtualTag, StringComparison.OrdinalIgnoreCase))
            {
                path = path.Substring(NasEnv.VirtualTag.Length);
            }

            if (path[0] != NasEnv.WebSeparator)
            {
                return path;
            }

            var userDao = _ResHolder.GetRes<UserDao>(token.user_id);
            if (userDao == null)
            {
                return path;
            }

            return GetNasPath($"/{userDao.codes}" + path);
        }

        private string GetClientPath(ScmUrTerminalDao token, string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return path;
            }

            var userDao = _ResHolder.GetRes<UserDao>(token.user_id);
            if (userDao == null)
            {
                return path;
            }

            var key = "/" + userDao.codes;
            if (path.StartsWith(key, StringComparison.OrdinalIgnoreCase))
            {
                path = path.Substring(key.Length);
            }

            return path;
        }

        private string GetTrashPath(ScmUrTerminalDao token, SyncResFileDao dao)
        {
            var userDao = _ResHolder.GetRes<UserDao>(token.user_id);
            var trash = userDao != null ? GetNasPath("/" + userDao.codes + NasEnv.PathTrash) : GetNasPath(NasEnv.PathTrash);
            FileUtils.CreateDir(trash);

            return FileUtils.Combine(trash, dao.id + FileUtils.GetExtension(dao.name));
        }

        private string GetNasPath(string path)
        {
            return _EnvConfig.GetDataPath($"/{NasEnv.DEF_NAS_DIR}" + path);
        }

        /// <summary>
        /// 根据路径级联创建目录，
        /// 说明：由于操作系统对路径长度的支持不同，此方法可能会抛出异常
        /// </summary>
        /// <param name="token"></param>
        /// <param name="path"></param>
        /// <param name="dirList">返回的上级列表</param>
        /// <returns></returns>
        private SyncResFileDao CreateRecursiveDirDao(ScmUrTerminalDao token, string path, List<SyncResFileDao> dirList = null)
        {
            LogUtils.Debug("CreateRecursiveDirDao:" + path);

            SyncResFileDao parentDao = new SyncResFileDao { id = NasEnv.DEF_SERVER_DIR_ID };

            var tmp = "";
            path = path.Trim(NasEnv.WebSeparator);
            foreach (var arr in path.Split(NasEnv.WebSeparator))
            {
                if (string.IsNullOrEmpty(arr))
                {
                    continue;
                }

                tmp += NasEnv.WebSeparator + arr;
                var dao = GetDirDaoByName(token.user_id, parentDao.id, arr);
                if (dao == null)
                {
                    dao = AddResDirDao(token, parentDao.id, arr, tmp);
                }
                else
                {
                    UpdateResDirDao(dao, token, arr, tmp, parentDao.id);
                }

                if (dirList != null)
                {
                    dirList.Add(dao);
                }

                parentDao = dao;
            }

            return parentDao;
        }

        private SyncResFileDao GetDirDaoByPath(ScmUrTerminalDao token, string path, List<SyncResFileDao> daoList)
        {
            LogUtils.Debug("GetDirDaoByPath:" + path);

            SyncResFileDao parentDao = new SyncResFileDao { id = NasEnv.DEF_SERVER_DIR_ID };

            var tmp = "";
            path = path.Trim(NasEnv.WebSeparator);
            foreach (var arr in path.Split(NasEnv.WebSeparator))
            {
                if (string.IsNullOrEmpty(arr))
                {
                    continue;
                }

                tmp += NasEnv.WebSeparator + arr;
                var dao = GetDirDaoByName(token.user_id, parentDao.id, arr);
                if (dao == null)
                {
                    return null;
                }
                daoList.Add(dao);

                parentDao = dao;
            }

            return parentDao;
        }

        private void DeleteResFileDao(ScmUrTerminalDao token, SyncResFileDao dao)
        {
            _SqlClient.Deleteable(dao).ExecuteCommand();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="token"></param>
        /// <param name="folderId"></param>
        /// <param name="dirId"></param>
        /// <param name="name"></param>
        /// <param name="path"></param>
        /// <returns></returns>
        private SyncResFileDao AddResDirDao(ScmUrTerminalDao token, long dirId, string name, string path)
        {
            var dao = new SyncResFileDao
            {
                user_id = token.user_id,
                type = ScmFileTypeEnum.Dir,
                name = name,
                path = path,
                modify_time = TimeUtils.GetUnixTime(),
                dir_id = dirId, // 根目录
            };
            dao.PrepareCreate(token.user_id);
            _SqlClient.Insertable(dao).ExecuteCommand();
            return dao;
        }

        /// <summary>
        /// 添加目录记录
        /// </summary>
        /// <param name="token"></param>
        /// <param name="dto"></param>
        /// <param name="dirId"></param>
        /// <returns></returns>
        private SyncResFileDao AddResDirDao(ScmUrTerminalDao token, NasLogFileDto dto, long dirId)
        {
            var dirDao = new SyncResFileDao
            {
                user_id = token.user_id,
                type = ScmFileTypeEnum.Dir,
                name = dto.name,
                path = dto.path,
                dir_id = dirId, // 根目录
            };
            dirDao.PrepareCreate(token.user_id);
            _SqlClient.Insertable(dirDao).ExecuteCommand();
            return dirDao;
        }

        /// <summary>
        /// 获取文档分类
        /// </summary>
        /// <param name="file"></param>
        /// <returns></returns>
        private ScmFileKindEnum GetFileKind(string file)
        {
            if (string.IsNullOrWhiteSpace(file))
            {
                return ScmFileKindEnum.Unknown;
            }

            var ext = FileUtils.GetExtension(file);
            if (string.IsNullOrEmpty(ext))
            {
                return ScmFileKindEnum.Unknown;
            }
            ext = ext.ToLower().TrimStart('.');

            return NasHelper.getKind(ext);
        }

        /// <summary>
        /// 添加文档记录
        /// </summary>
        /// <param name="token"></param>
        /// <param name="dirId"></param>
        /// <param name="path"></param>
        /// <param name="name"></param>
        /// <param name="hash"></param>
        /// <param name="size"></param>
        /// <returns></returns>
        private SyncResFileDao AddResDocDao(ScmUrTerminalDao token, long dirId, string path, string name, string hash, long size, long time)
        {
            var kind = GetFileKind(name);
            var dirDao = new SyncResFileDao
            {
                user_id = token.user_id,
                type = ScmFileTypeEnum.Doc,
                kind = kind,
                name = name,
                path = path,
                hash = hash,
                size = size,
                modify_time = time,
                dir_id = dirId, // 根目录
            };
            _SqlClient.Insertable(dirDao).ExecuteCommand();
            return dirDao;
        }

        /// <summary>
        /// 根据Dto创建文件Dao
        /// </summary>
        /// <param name="token"></param>
        /// <param name="logDto"></param>
        /// <param name="dirId"></param>
        /// <returns></returns>
        private SyncResFileDao AddResFileByDto(ScmUrTerminalDao token, NasLogFileDto logDto, long dirId)
        {
            LogUtils.Debug("添加文件记录" + logDto.path);

            var docDao = logDto.Adapt<SyncResFileDao>();
            docDao.user_id = token.user_id;
            docDao.dir_id = dirId;
            docDao.PrepareCreate(token.user_id);
            _SqlClient.Insertable(docDao).ExecuteCommand();
            return docDao;
        }

        /// <summary>
        /// 记录操作日志
        /// </summary>
        /// <param name="token"></param>
        /// <param name="logDto"></param>
        /// <returns></returns>
        private void AddLogFileByDto(ScmUrTerminalDao token, NasLogFileDto logDto, long resId, long dirId, List<SyncResFileDao> parentList)
        {
            var logDao = logDto.Adapt<SyncLogFileDao>();
            logDao.user_id = token.user_id;
            logDao.terminal_id = token.id;
            logDao.folder_id = logDto.folder_id;
            logDao.res_id = resId;
            logDao.dir_id = dirId;
            logDao.terminal_id = token.id;
            logDao.PrepareCreate(token.user_id);
            _SqlClient.Insertable(logDao).ExecuteCommand();

            if (parentList == null)
            {
                LogUtils.Error("AddLogFileByDto", "父级列表为空，无法记录文件夹日志");
                return;
            }

            // 按文件夹记录日志
            var folderList = ListFolderDao(token.user_id);
            foreach (var folder in folderList)
            {
                if (folder.id == logDto.folder_id)
                {
                    continue;
                }

                // 匹配不到父级目录
                var parent = parentList.Find(a => a.id == folder.res_id);
                if (parent == null)
                {
                    continue;
                }

                var tmpDao = new SyncLogFolderDao();
                tmpDao.user_id = token.user_id;
                tmpDao.terminal_id = folder.terminal_id;
                tmpDao.folder_id = folder.id;
                tmpDao.log_id = logDao.id;
                tmpDao.PrepareCreate(token.user_id);
                _SqlClient.Insertable(tmpDao).ExecuteCommand();

                _ = PulishToMqttAsync(tmpDao, logDao);
            }
        }

        /// <summary>
        /// 发布到Mqtt
        /// </summary>
        /// <param name="token"></param>
        /// <param name="folderDao"></param>
        /// <param name="fileDao"></param>
        /// <returns></returns>
        private async Task PulishToMqttAsync(SyncLogFolderDao folderDao, SyncLogFileDao fileDao)
        {
            var dto = new NasLogFileDto
            {
                id = folderDao.id,
                terminal_id = fileDao.terminal_id,
                folder_id = fileDao.folder_id,
                res_id = fileDao.res_id,
                dir_id = fileDao.dir_id,
                type = fileDao.type,
                name = fileDao.name,
                path = fileDao.path,
                hash = fileDao.hash,
                size = fileDao.size,
                modify_time = fileDao.modify_time,
                opt = fileDao.opt,
                dir = fileDao.dir,
                src = fileDao.src
            };
            var json = dto.ToJsonString();
            var topic = $"nas/{folderDao.terminal_id}/folder";

            if (!_Publisher.IsConnected)
            {
                await _Publisher.ConnectAsync();
            }

            LogUtils.Info("PulishToMqttAsync", $"发布到Mqtt: {topic} -> {json}");
            await _Publisher.PublishAsync(topic, json, MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce);
        }

        private SyncCfgFolderDao GetCfgFolderDaoById(long folderId)
        {
            return _SqlClient.Queryable<SyncCfgFolderDao>()
                 .Where(a => a.id == folderId && a.row_status == ScmRowStatusEnum.Enabled)
                 .First();
        }

        private void TryAnalyzeFileAsync(ScmUrTerminalDao token, SyncResFileDao dao, NasOptEnums opt)
        {
            if (dao.kind == ScmFileKindEnum.Image)
            {
                TryAnalyzeImageAsync(token, dao, opt);
            }
        }

        /// <summary>
        /// 尝试对图片文件入队异步分析
        /// </summary>
        /// <param name="token">终端信息</param>
        /// <param name="dao">同步数据</param>
        private async void TryAnalyzeImageAsync(ScmUrTerminalDao token, SyncResFileDao dao, NasOptEnums opt)
        {
            try
            {
                if (dao.kind != ScmFileKindEnum.Image)
                {
                    return;
                }

                var nativePath = GetNativePath(token, dao.path);
                if (string.IsNullOrEmpty(nativePath) || !File.Exists(nativePath))
                {
                    LogUtils.Debug("ImageAnalysis", $"图片文件不存在，跳过分析: {dao.path}");
                    return;
                }

                await _ImageAnalysisQueue.EnqueueAsync(new ImageAnalysisTask
                {
                    ImagePath = nativePath,
                    ResId = dao.id,
                    Opt = opt
                });
            }
            catch (Exception ex)
            {
                LogUtils.Error("ImageAnalysis", $"图片分析任务入队失败: {dao.path}", ex.Message);
            }
        }
        #endregion
    }
}
