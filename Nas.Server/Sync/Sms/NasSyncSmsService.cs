using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Service;
using Com.Scm.Sys.Sms;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Sync.Sms
{
    /// <summary>
    /// 核心业务逻辑说明：
    /// 1、短信数据仅和具体的设备相关，不需要做设备之间的同步；
    /// 2、短信的modify_time默认使用客户端上传的modify_time;
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasSyncSmsService : AppService
    {
        private IJwtTokenHolder _JwtHolder;

        public NasSyncSmsService(ISqlSugarClient sqlClient,
            EnvConfig envConfig,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder)
        {
            _SqlClient = sqlClient;
            _EnvConfig = envConfig;
            _JwtHolder = jwtHolder;
            _ResHolder = resHolder;
        }

        /// <summary>
        /// 分页下载
        /// </summary>
        /// <returns></returns>
        public async Task<ScmPageResultDto<SyncAppSmsDto>> GetPullAsync(NasSyncSearchRequest request)
        {
            var token = _JwtHolder.GetToken();

            var daoResult = await _SqlClient.Queryable<ScmSysSmsDao>()
                .Where(a => a.terminal_id == token.terminal_id && a.row_delete == ScmRowDeleteEnum.No)
                .WhereIF(request.time > 0, a => a.sync_time > request.time)
                .OrderBy(a => a.sync_time, OrderByType.Desc)
                .OrderBy(a => a.id, OrderByType.Asc)
                .ToPageAsyncV2(request.page, request.limit);

            var dvoResult = new ScmPageResultDto<SyncAppSmsDto>();
            dvoResult.TotalPages = daoResult.TotalPages;
            dvoResult.TotalItems = daoResult.TotalItems;

            var items = new List<SyncAppSmsDto>();
            foreach (var dao in daoResult.Items)
            {
                ReadFile(dao);

                var dto = dao.Clone<SyncAppSmsDto>();
                dto.nas_id = dao.id;
                items.Add(dto);
            }
            dvoResult.Items = items;

            return dvoResult;
        }

        /// <summary>
        /// 增量上传
        /// </summary>
        /// <returns></returns>
        public async Task<SyncAppSmsDto> PostPushAsync(SyncAppSmsDto dto)
        {
            var token = _JwtHolder.GetToken();

            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.nas_id))
            {
                await CreateSms(token, dto);
                return dto;
            }

            var dao = await _SqlClient.Queryable<ScmSysSmsDao>().FirstAsync(a => a.id == dto.nas_id);
            if (dao == null)
            {
                // nas_id 存在但服务端找不到 → 已被删除，通知客户端
                dto.sync_result = NasSyncResultEnum.NotFound;
                return dto;
            }

            // 情况2：基线一致 → 无冲突
            if (dto.sync_time == dao.sync_time)
            {
                await UpdateSms(dto, dao);
                return dto;
            }

            // 情况3：基线不一致 → 整体 LWW
            if (dto.sync_time > dao.sync_time)
            {
                await UpdateSms(dto, dao);
                return dto;
            }

            // 服务端更新 → 拒绝客户端，下发服务端版本
            dto = dao.Adapt(dto);
            dto.nas_id = dao.id;
            dto.sync_time = dao.sync_time;
            dto.sync_result = NasSyncResultEnum.Rejected;
            return dto;
        }

        private async Task UpdateSms(SyncAppSmsDto dto, ScmSysSmsDao dao)
        {
            dao = dto.Clone(dao);
            await _SqlClient.UpdateAsync(dao);

            SaveFile(dao, dto);

            dto.sync_time = dao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;

            //var qty = _SqlClient.Queryable<ScmSysSmsDao>().Where(a => a.thread_id == dao.thread_id && a.row_delete == ScmRowDeleteEnum.No).Count();
            //var rowDelete = qty == 0 ? ScmRowDeleteEnum.Yes : ScmRowDeleteEnum.No;
            //_SqlClient.Updateable<ScmSysSmsThreadDao>()
            //    .SetColumns(a => a.rowd == rowDelete)
            //    .Where(a => a.id == dao.thread_id)
            //    .ExecuteCommand();
        }

        private async Task CreateSms(ScmToken token, SyncAppSmsDto dto)
        {
            var threadDao = await _SqlClient.Queryable<ScmSysSmsThreadDao>()
                .Where(a => a.address == dto.address)
                .FirstAsync();
            if (threadDao == null)
            {
                threadDao = new ScmSysSmsThreadDao();
                threadDao.address = dto.address;
                threadDao.name = dto.address;
                threadDao.body = dto.body;
                threadDao.time = dto.modify_time;
                await _SqlClient.InsertAsync(threadDao);
            }
            else
            {
                threadDao.body = dto.body;
                threadDao.time = dto.modify_time;
                await _SqlClient.UpdateAsync(threadDao);
            }

            var dao = dto.Clone<ScmSysSmsDao>();
            dao.id = 0;
            dao.thread_id = threadDao.id;
            dao.user_id = token.user_id;
            dao.terminal_id = token.terminal_id;
            dao.res_id = dto.res_id;
            dao.row_delete = ScmRowDeleteEnum.No;
            await _SqlClient.InsertAsync(dao);

            SaveFile(dao, dto);

            dto.nas_id = dao.id;
            dto.sync_time = dao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }

        private void ReadFile(ScmSysSmsDao dao)
        {
            if (dao.files < 1)
            {
                return;
            }
            dao.body = _EnvConfig.ReadFile(ScmSysSmsDao.FOLDER_NAME, dao.GetFileName());
        }

        private void SaveFile(ScmSysSmsDao dao, SyncAppSmsDto dto)
        {
            if (dao.files < 1)
            {
                return;
            }

            _EnvConfig.SaveFile(ScmSysSmsDao.FOLDER_NAME, dao.GetFileName(), dto.body);
        }
    }
}