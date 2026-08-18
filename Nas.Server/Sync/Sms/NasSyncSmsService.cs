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
            var result = await _SqlClient.Queryable<ScmSysSmsDao>()
                .Where(a => a.row_delete == ScmRowDeleteEnum.No)
                .WhereIF(request.time > 0, a => a.modify_time > request.time)
                .OrderBy(a => a.modify_time, OrderByType.Desc)
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select<SyncAppSmsDto>()
                .ToPageAsyncV2(request.page, request.limit);

            return result;
        }

        /// <summary>
        /// 增量上传
        /// </summary>
        /// <returns></returns>
        public async Task<SyncAppSmsDto> PostPushAsync(SyncAppSmsDto dto)
        {
            var token = _JwtHolder.GetToken();
            var time = TimeUtils.GetUnixTime();

            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.nas_id))
            {
                await CreateSms(token, dto, time);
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
            if (dto.last_sync_time == dao.modify_time)
            {
                dao = dto.Adapt(dao);
                dao.modify_time = time;
                await _SqlClient.UpdateAsync(dao);

                SaveFile(dao, dto);

                dto.last_sync_time = dao.modify_time;
                dto.sync_result = NasSyncResultEnum.Accepted;
                return dto;
            }

            // 情况3：基线不一致 → 整体 LWW
            if (dto.modify_time > dao.modify_time)
            {
                dao = dto.Adapt(dao);
                dao.modify_time = time;
                await _SqlClient.UpdateAsync(dao);

                SaveFile(dao, dto);

                dto.last_sync_time = dao.modify_time;
                dto.sync_result = NasSyncResultEnum.Accepted;
                return dto;
            }

            // 服务端更新 → 拒绝客户端，下发服务端版本
            dto = dao.Adapt(dto);
            dto.last_sync_time = dao.modify_time;
            dto.sync_result = NasSyncResultEnum.Rejected;
            return dto;
        }

        private async Task CreateSms(ScmToken token, SyncAppSmsDto dto, long time)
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

            var smsDao = dto.Adapt<ScmSysSmsDao>();
            smsDao.thread_id = threadDao.id;
            smsDao.user_id = token.user_id;
            smsDao.terminal_id = token.terminal_id;
            smsDao.modify_time = time;
            await _SqlClient.InsertAsync(smsDao);

            SaveFile(smsDao, dto);

            dto.nas_id = smsDao.id;
            dto.last_sync_time = smsDao.modify_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }

        private void SaveFile(ScmSysSmsDao dao, SyncAppSmsDto dto)
        {
            if (dao.files < 1)
            {
                return;
            }

            _EnvConfig.SaveFile(ScmSysSmsDao.FILE_DIR, dao.id + ".txt", dto.body);
        }
    }
}