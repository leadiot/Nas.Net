using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Mqtt;
using Com.Scm.Nas.Cfg;
using Com.Scm.Nas.Log;
using Com.Scm.Nas.Res.File.Dvo;
using Com.Scm.Nas.Res.File.Rnr;
using Com.Scm.Nas.Res.Trash.Rnr;
using Com.Scm.Nas.Sync;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Ur;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Res.Trash
{
    /// <summary>
    /// 回收站服务
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasResTrashService : ApiService
    {
        protected readonly IJwtTokenHolder _jwtHolder;
        protected readonly IMqttPublisher _Publisher;

        public NasResTrashService(ISqlSugarClient sqlClient,
            EnvConfig envConfig,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher)
        {
            _SqlClient = sqlClient;
            _EnvConfig = envConfig;
            _jwtHolder = jwtHolder;
            _ResHolder = resHolder;
            _Publisher = publisher;
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasResFileDvo>> GetPagesAsync(SearchRequest request)
        {
            var token = _jwtHolder.GetToken();

            if (!IsNormalId(request.dir_id))
            {
                request.dir_id = NasEnv.DEF_SERVER_DIR_ID;
            }

            var result = await _SqlClient.Queryable<NasResFileDao>()
                .Where(a => a.user_id == token.user_id && a.s_delete == ScmBoolEnum.True)
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                //.WhereIF(IsValidId(request.option_id), a => a.option_id == request.option_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .OrderBy(a => a.type, OrderByType.Asc)
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasResFileDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            Prepare(result.Items);
            return result;
        }

        /// <summary>
        /// 恢复指定文件
        /// </summary>
        /// <param name="request">待恢复的记录ID</param>
        /// <returns></returns>
        public async Task<List<long>> PostRestoreAsync(TrashRequest request)
        {
            var token = _jwtHolder.GetToken();

            var ids = request?.ids ?? new List<long>();
            if (ids.Count == 0)
            {
                throw new BusinessException("请选择要恢复的记录！");
            }

            var daoList = await _SqlClient.Queryable<NasResFileDao>()
                .Where(a => a.user_id == token.user_id && a.s_delete == ScmBoolEnum.True && ids.Contains(a.id))
                .ToListAsync();

            var idList = new List<long>();
            foreach (var dao in daoList)
            {
                if (DoRestoreFile(token, dao))
                {
                    idList.Add(dao.id);
                }
            }

            return idList;
        }

        /// <summary>
        /// 清空回收站
        /// </summary>
        /// <param name="request">待删除的记录ID，为空时表示全部</param>
        /// <returns></returns>
        public async Task<List<long>> PostClearAsync(TrashRequest request)
        {
            var token = _jwtHolder.GetToken();

            var ids = request?.ids ?? new List<long>();

            var daoList = await _SqlClient.Queryable<NasResFileDao>()
                    .Where(a => a.user_id == token.user_id && a.s_delete == ScmBoolEnum.True)
                    .WhereIF(ids.Count > 0, a => ids.Contains(a.id))
                    .ToListAsync();

            var idList = new List<long>();
            foreach (var dao in daoList)
            {
                if (DoClearFile(token, dao))
                {
                    idList.Add(dao.id);
                }
            }

            return idList;
        }

        #region 恢复文件
        private const string TAG_RESTORE_FILE = "恢复文件";

        /// <summary>
        /// 恢复文件
        /// </summary>
        /// <param name="dao"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private bool DoRestoreFile(ScmToken token, NasResFileDao dao)
        {
            LogUtils.Info(TAG_RESTORE_FILE, "恢复文件", dao.path);

            if (dao == null)
            {
                return false;
            }

            if (dao.type == ScmFileTypeEnum.Dir)
            {
                return DoRestoreDir(token, dao);
            }

            if (dao.type == ScmFileTypeEnum.Doc)
            {
                return DoRestoreDoc(token, dao);
            }

            LogUtils.Error(TAG_RESTORE_FILE, "未知的文件类型：" + dao.type);
            //result.SetFailure("未知的文件类型：" + dao.type);
            return false;
        }

        private List<NasResFileDao> GetParentDaoList(NasResFileDao dao)
        {
            var list = new List<NasResFileDao>();
            var parentDao = dao;
            while (true)
            {
                parentDao = _SqlClient.Queryable<NasResFileDao>().First(a => a.id == parentDao.dir_id);
                if (parentDao == null)
                {
                    break;
                }
                list.Add(parentDao);
            }

            return list;
        }

        /// <summary>
        /// 恢复文档
        /// 如果没有数据记录，则不做任何操作，仅删除有数据记录的目录
        /// </summary>
        /// <param name="dao"></param>
        /// <returns></returns>
        private bool DoRestoreDoc(ScmToken token, NasResFileDao dao)
        {
            LogUtils.Info(TAG_RESTORE_FILE, "恢复文档", dao.path);

            var parentList = GetParentDaoList(dao);

            var trashPath = GetTrashPath(dao);
            if (!FileUtils.ExistsDoc(trashPath))
            {
                return false;
            }

            var dstFile = _EnvConfig.GetNasPath(token.user_codes, dao.path);

            FileUtils.MoveDoc(trashPath, dstFile, true);
            LogUtils.Debug(TAG_RESTORE_FILE, $"恢复删除文档：{trashPath} -> {dstFile}");

            DoRestoreDocDao(dao);

            AddLogFileByDao(token, dao, NasOptEnums.Create, parentList);

            LogUtils.Info(TAG_RESTORE_FILE, "文档删除完成", dao.path);
            //result.SetSuccess(resId, ver);

            return true;
        }

        /// <summary>
        /// 恢复文档数据
        /// </summary>
        /// <param name="dao"></param>
        private void DoRestoreDocDao(NasResFileDao dao)
        {
            dao.s_delete = ScmBoolEnum.False;
            dao.is_delete = dao.p_delete;
            _SqlClient.Update(dao);
        }

        /// <summary>
        /// 恢复目录
        /// </summary>
        /// <param name="dao"></param>
        /// <returns></returns>
        private bool DoRestoreDir(ScmToken token, NasResFileDao dao)
        {
            LogUtils.Info(TAG_RESTORE_FILE, "删除目录", dao.path);

            var parentList = GetParentDaoList(dao);

            var trashPath = GetTrashPath(dao);
            if (!FileUtils.ExistsDir(trashPath))
            {
                return false;
            }

            var dstFile = _EnvConfig.GetNasPath(dao.path);
            // MoveDir(src, dst)：从回收站取回原目录，参数顺序不能反
            FileUtils.MoveDir(trashPath, dstFile, true);
            LogUtils.Debug(TAG_RESTORE_FILE, $"恢复删除目录：{trashPath} -> {dstFile}");

            // 文件较多时，需要开始事务
            _SqlClient.Ado.BeginTran();
            DoRestoreDirDao(dao);
            _SqlClient.Ado.CommitTran();

            AddLogFileByDao(token, dao, NasOptEnums.Create, parentList);

            LogUtils.Info(TAG_RESTORE_FILE, "目录删除完成", dao.path);
            //result.SetSuccess(resId, ver);
            return true;
        }

        /// <summary>
        /// 删除目录数据
        /// </summary>
        /// <param name="dao"></param>
        private void DoRestoreDirDao(NasResFileDao dao)
        {
            dao.s_delete = ScmBoolEnum.False;
            dao.is_delete = dao.p_delete;
            _SqlClient.Updateable(dao).ExecuteCommand();

            DoRestoreDirSubDao(dao);
        }

        /// <summary>
        /// 级联删除目录数据（子级）
        /// </summary>
        /// <param name="parent"></param>
        /// <param name="isDelete"></param>
        private void DoRestoreDirSubDao(NasResFileDao parent)
        {
            var dirList = _SqlClient.Queryable<NasResFileDao>()
                .Where(a => a.type == ScmFileTypeEnum.Dir && a.dir_id == parent.id && a.s_delete == ScmBoolEnum.False)
                .ToList();
            foreach (var dir in dirList)
            {
                DoRestoreDirSubDao(dir);
            }

            _SqlClient.Updateable<SyncResFileDao>()
                .SetColumns(a => a.p_delete == ScmBoolEnum.False)
                .SetColumns(a => a.is_delete == a.s_delete)
                .Where(a => a.dir_id == parent.id && a.s_delete == ScmBoolEnum.False)
                .ExecuteCommand();
        }
        #endregion

        #region 清空回收站
        private const string TAG_CLEAR_TRASH = "清空回收站";

        /// <summary>
        /// 恢复文件
        /// </summary>
        /// <param name="dao"></param>
        /// <param name="result"></param>
        /// <returns></returns>
        private bool DoClearFile(ScmToken token, NasResFileDao dao)
        {
            LogUtils.Info(TAG_CLEAR_TRASH, "清空文件", dao.path);

            if (dao == null)
            {
                return false;
            }

            if (dao.type == ScmFileTypeEnum.Dir)
            {
                return DoClearDir(token, dao);
            }

            if (dao.type == ScmFileTypeEnum.Doc)
            {
                return DoClearDoc(token, dao);
            }

            LogUtils.Error(TAG_CLEAR_TRASH, "未知的文件类型：" + dao.type);
            //result.SetFailure("未知的文件类型：" + dao.type);
            return false;
        }

        /// <summary>
        /// 恢复文档
        /// 如果没有数据记录，则不做任何操作，仅删除有数据记录的目录
        /// </summary>
        /// <param name="dao"></param>
        /// <returns></returns>
        private bool DoClearDoc(ScmToken token, NasResFileDao dao)
        {
            LogUtils.Info(TAG_CLEAR_TRASH, "清空文档", dao.path);

            var parentList = GetParentDaoList(dao);

            var trashPath = GetTrashPath(dao);
            if (!FileUtils.ExistsDoc(trashPath))
            {
                return false;
            }

            FileUtils.DeleteDoc(trashPath);
            LogUtils.Debug(TAG_CLEAR_TRASH, $"清空删除文档：{trashPath}");

            DoClearDocDao(dao);

            LogUtils.Info(TAG_CLEAR_TRASH, "文档删除完成", dao.path);
            //result.SetSuccess(resId, ver);

            return true;
        }

        /// <summary>
        /// 清空文档数据
        /// </summary>
        /// <param name="dao"></param>
        private void DoClearDocDao(NasResFileDao dao)
        {
            _SqlClient.Deleteable(dao).ExecuteCommand();
        }

        /// <summary>
        /// 清空目录
        /// </summary>
        /// <param name="dao"></param>
        /// <returns></returns>
        private bool DoClearDir(ScmToken token, NasResFileDao dao)
        {
            LogUtils.Info(TAG_CLEAR_TRASH, "清空目录", dao.path);

            var trashPath = GetTrashPath(dao);
            if (!FileUtils.ExistsDir(trashPath))
            {
                return false;
            }

            FileUtils.DeleteDir(trashPath, true);
            LogUtils.Debug(TAG_CLEAR_TRASH, $"清空回收站目录：{trashPath}");

            // 文件较多时，需要开始事务
            _SqlClient.Ado.BeginTran();
            DoClearDirDao(dao);
            _SqlClient.Ado.CommitTran();

            // 清空是永久删除，不再给同步端写 Create 日志，否则各端会把文件重新下载回来

            LogUtils.Info(TAG_CLEAR_TRASH, "目录清除完成", dao.path);
            //result.SetSuccess(resId, ver);
            return true;
        }

        /// <summary>
        /// 删除目录数据
        /// </summary>
        /// <param name="dao"></param>
        private void DoClearDirDao(NasResFileDao dao)
        {
            DoClearDirSubDao(dao);

            _SqlClient.Deleteable(dao).ExecuteCommand();
        }

        /// <summary>
        /// 级联删除目录数据（子级）
        /// </summary>
        /// <param name="parent"></param>
        private void DoClearDirSubDao(NasResFileDao parent)
        {
            var dirList = _SqlClient.Queryable<NasResFileDao>()
                .Where(a => a.type == ScmFileTypeEnum.Dir && a.dir_id == parent.id)
                .ToList();
            foreach (var dir in dirList)
            {
                DoClearDirSubDao(dir);
            }

            // 清空是永久删除：子级台账与同步资源一并物理删除
            _SqlClient.Deleteable<NasResFileDao>()
                .Where(a => a.dir_id == parent.id)
                .ExecuteCommand();
        }
        #endregion

        /// <summary>
        /// 获取记录的回收站存储路径
        /// </summary>
        /// <param name="dao"></param>
        /// <returns></returns>
        private string GetTrashPath(NasResFileDao dao)
        {
            var userDao = _ResHolder.GetRes<UserDao>(dao.user_id);
            var trash = userDao != null ? _EnvConfig.GetNasPath(userDao.codes, NasEnv.PathTrash) : _EnvConfig.GetNasPath(NasEnv.PathTrash);
            FileUtils.CreateDir(trash);

            return FileUtils.Combine(trash, dao.id + FileUtils.GetExtension(dao.name));
        }

        /// <summary>
        /// 记录操作日志
        /// </summary>
        /// <param name="token"></param>
        /// <param name="resDao"></param>
        /// <returns></returns>
        protected void AddLogFileByDao(ScmToken token, NasResFileDao resDao, NasOptEnums opt, List<NasResFileDao> parentList)
        {
            var folderId = NasEnv.DEFAULT_ID;

            var logDao = NasLogFileDao.FromResFileDao(resDao, opt, null);
            logDao.user_id = token.user_id;
            logDao.terminal_id = token.terminal_id;
            logDao.folder_id = folderId;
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
                if (folder.id == folderId)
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
                //tmpDao.res_id = logDao.id;
                tmpDao.log_id = logDao.id;
                tmpDao.PrepareCreate(token.user_id);
                _SqlClient.Insertable(tmpDao).ExecuteCommand();

                //_ = PulishToMqttAsync(tmpDao, logDao);
            }
        }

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
    }
}
