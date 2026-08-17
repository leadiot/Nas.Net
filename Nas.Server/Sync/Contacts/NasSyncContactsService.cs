using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Sync.Contacts
{
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasSyncContactsService : AppService
    {
        private IJwtTokenHolder _JwtHolder;

        public NasSyncContactsService(ISqlSugarClient sqlClient,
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
        public async Task<ScmPageResultDto<SyncAppContactsDto>> GetPullAsync(NasSyncSearchRequest request)
        {
            var result = await _SqlClient.Queryable<SyncAppContactsDao>()
                .Where(a => a.row_delete == ScmRowDeleteEnum.No)
                .WhereIF(request.time > 0, a => a.modify_time > request.time)
                .OrderBy(a => a.modify_time, OrderByType.Desc)
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select<SyncAppContactsDto>()
                .ToPageAsyncV2(request.page, request.limit);

            return result;
        }

        /// <summary>
        /// 增量上传
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous]
        public async Task<SyncAppContactsDto> PostPushAsync(SyncAppContactsDto dto)
        {
            var token = _JwtHolder.GetToken();

            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.nas_id))
            {
                var notesDao = dto.Adapt<SyncAppContactsDao>();
                notesDao.user_id = token.user_id;
                await _SqlClient.InsertAsync(notesDao);
                dto.nas_id = notesDao.id;
                dto.last_sync_time = notesDao.modify_time;
                dto.sync_result = NasSyncResultEnum.Accepted;
                return dto;
            }

            var dao = await _SqlClient.Queryable<SyncAppContactsDao>().FirstAsync(a => a.id == dto.nas_id);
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
                await _SqlClient.UpdateAsync(dao);
                dto.last_sync_time = dao.modify_time;
                dto.sync_result = NasSyncResultEnum.Accepted;
                return dto;
            }

            // 情况3：基线不一致 → 整体 LWW
            if (dto.modify_time > dao.modify_time)
            {
                dao = dto.Adapt(dao);
                await _SqlClient.UpdateAsync(dao);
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
    }
}