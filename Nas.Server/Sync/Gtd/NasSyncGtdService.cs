using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Service;
using Com.Scm.Sys.Gtd;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Sync.Gtd
{
    //[AllowAnonymous]
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasSyncGtdService : AppService
    {
        private IJwtTokenHolder _JwtHolder;

        public NasSyncGtdService(ISqlSugarClient sqlClient,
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
        public async Task<ScmPageResultDto<SyncAppGtdDto>> GetPullAsync(NasSyncSearchRequest request)
        {
            var result = await _SqlClient.Queryable<GtdHeaderDao>()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(request.time > 0, a => a.sync_time > request.time)
                .OrderBy(a => a.sync_time, OrderByType.Desc)
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select<SyncAppGtdDto>()
                .ToPageAsyncV2(request.page, request.limit);

            foreach (var item in result.Items)
            {
                item.nas_id = item.id;
            }

            return result;
        }

        /// <summary>
        /// 增量上传
        /// </summary>
        /// <returns></returns>
        public async Task<SyncAppGtdDto> PostPushAsync(SyncAppGtdDto dto)
        {
            var token = _JwtHolder.GetToken();
            var time = TimeUtils.GetUnixTime();

            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.id))
            {
                await CreateGtd(token, dto, time);
                return dto;
            }

            var resDao = await _SqlClient.Queryable<GtdHeaderDao>().FirstAsync(a => a.id == dto.nas_id);
            // 情况2：nas_id 存在但服务端找不到 → 已被删除，通知客户端
            if (resDao == null)
            {
                dto.sync_result = NasSyncResultEnum.NotFound;
                return dto;
            }

            // 情况3：基线一致 → 无冲突
            if (dto.sync_time == resDao.sync_time)
            {
                await UpdateGtd(dto, resDao, time);
                return dto;
            }

            // 情况4：基线不一致 → 整体 LWW
            if (dto.sync_time > resDao.sync_time)
            {
                await UpdateGtd(dto, resDao, time);
                return dto;
            }

            dto.sync_time = resDao.sync_time;
            dto.sync_result = NasSyncResultEnum.Rejected;
            return dto;
        }

        private async Task UpdateGtd(SyncAppGtdDto dto, GtdHeaderDao dao, long time)
        {
            dao = dto.Clone(dao);
            dao.sync_time = time;
            await _SqlClient.UpdateAsync(dao);

            dto.sync_time = dao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }

        private async Task CreateGtd(ScmToken token, SyncAppGtdDto dto, long time)
        {
            var dao = dto.Clone<GtdHeaderDao>();
            dao.sync_time = time;
            dao.user_id = token.user_id;
            dao.terminal_id = token.terminal_id;
            dao.row_delete = ScmRowDeleteEnum.No;
            await _SqlClient.InsertAsync(dao);

            dto.nas_id = dao.id;
            dto.sync_time = dao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }
    }
}
