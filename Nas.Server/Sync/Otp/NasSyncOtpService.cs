using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Nas.App;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Sync.Otp
{
    //[AllowAnonymous]
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasSyncOtpService : AppService
    {
        private IJwtTokenHolder _JwtHolder;

        public NasSyncOtpService(ISqlSugarClient sqlClient,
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
        public async Task<ScmPageResultDto<SyncAppOtpDto>> GetPullAsync(NasSyncSearchRequest request)
        {
            var token = _JwtHolder.GetToken();

            var daoResult = await _SqlClient.Queryable<NasAppOtpTerminalDao, SyncAppOtpDao>((a, b) => a.sys_id == b.id)
                .Where((a, b) => a.terminal_id == token.terminal_id && a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(request.time > 0, (a, b) => a.sync_time > request.time)
                .OrderBy((a, b) => a.sync_time, OrderByType.Desc)
                .OrderBy((a, b) => a.id, OrderByType.Asc)
                .Select<SyncAppOtpDao>()
                .ToPageAsyncV2(request.page, request.limit);

            var dvoResult = new ScmPageResultDto<SyncAppOtpDto>();
            dvoResult.TotalPages = daoResult.TotalPages;
            dvoResult.TotalItems = daoResult.TotalItems;

            var items = new List<SyncAppOtpDto>();
            foreach (var dao in daoResult.Items)
            {
                var dto = dao.Clone<SyncAppOtpDto>();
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
        public async Task<SyncAppOtpDto> PostPushAsync(SyncAppOtpDto dto)
        {
            var token = _JwtHolder.GetToken();
            var time = TimeUtils.GetUnixTime();

            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.nas_id))
            {
                await CreateOtp(token, dto, time);
                return dto;
            }

            var cfgDao = await _SqlClient.Queryable<NasAppOtpTerminalDao>().FirstAsync(a => a.id == dto.nas_id);
            // 情况2：nas_id 存在但服务端找不到 → 已被删除，通知客户端
            if (cfgDao == null)
            {
                dto.sync_result = NasSyncResultEnum.NotFound;
                return dto;
            }

            // 情况3：基线一致 → 无冲突
            if (dto.sync_time == cfgDao.sync_time)
            {
                await UpdateOtp(dto, cfgDao, time);
                return dto;
            }

            // 情况4：基线不一致 → 整体 LWW
            if (dto.sync_time > cfgDao.sync_time)
            {
                await UpdateOtp(dto, cfgDao, time);
                return dto;
            }

            // 服务端更新 → 拒绝客户端，下发服务端版本
            var resDao = await _SqlClient.Queryable<SyncAppOtpDao>().FirstAsync(a => a.id == cfgDao.sys_id);
            dto = resDao.Adapt(dto);

            dto.nas_id = cfgDao.id;
            dto.sync_time = cfgDao.sync_time;
            dto.sync_result = NasSyncResultEnum.Rejected;
            return dto;
        }

        private async Task UpdateOtp(SyncAppOtpDto dto, NasAppOtpTerminalDao cfgDao, long time)
        {
            var resDao = await _SqlClient.Queryable<SyncAppOtpDao>().FirstAsync(a => a.id == cfgDao.sys_id);
            if (resDao == null)
            {
                resDao = new SyncAppOtpDao();
            }
            resDao = dto.Clone(resDao);
            resDao.sync_time = time;
            await _SqlClient.UpdateAsync(resDao);

            cfgDao.row_delete = dto.row_delete;
            cfgDao.sync_time = resDao.sync_time;
            await _SqlClient.UpdateAsync(cfgDao);

            dto.nas_id = cfgDao.id;
            dto.sync_time = cfgDao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }

        private async Task CreateOtp(ScmToken token, SyncAppOtpDto dto, long time)
        {
            var resDao = dto.Clone<SyncAppOtpDao>();
            resDao.user_id = token.user_id;
            resDao.terminal_id = token.terminal_id;
            resDao.sync_time = time;
            resDao.row_delete = ScmRowDeleteEnum.No;
            await _SqlClient.InsertAsync(resDao);

            var cfgDao = new NasAppOtpTerminalDao();
            cfgDao.sys_id = resDao.id;
            cfgDao.terminal_id = token.terminal_id;
            cfgDao.sync_time = resDao.sync_time;
            cfgDao.row_delete = ScmRowDeleteEnum.No;
            await _SqlClient.InsertAsync(cfgDao);

            dto.nas_id = cfgDao.id;
            dto.sync_time = cfgDao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }
    }
}
