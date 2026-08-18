using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Nas.App;
using Com.Scm.Service;
using Com.Scm.Sys.Notes;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Sync.Notes
{
    /// <summary>
    /// 核心业务逻辑说明：
    /// 1、scm_sys_notes仅记录和便签有关的关键信息；
    /// 2、scm_sys_notes表中的terminal_id记录首次创建时的来源设备；
    /// 3、便签可以由用户决定存在于哪个设备上，由scm_sys_notes_terminal表维护；
    /// 4、设备上的便签保持对scm_sys_notes_terminal表中id的引用（不是对scm_sys_notes表中id的引用）；
    /// 5、和设备有关附加参数记录到scm_sys_notes_terminal表中os_params字段；
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasSyncNotesService : AppService
    {
        private IJwtTokenHolder _JwtHolder;

        public NasSyncNotesService(ISqlSugarClient sqlClient,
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
        public async Task<ScmPageResultDto<SyncAppNotesDto>> GetPullAsync(NasSyncSearchRequest request)
        {
            var token = _JwtHolder.GetToken();

            var result = await _SqlClient.Queryable<ScmSysNotesDao, ScmSysContactsTerminalDao>((a, b) => a.id == b.sys_id)
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(request.time > 0, (a, b) => b.modify_time > request.time)
                .OrderBy((a, b) => a.modify_time, OrderByType.Desc)
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select<SyncAppNotesDto>()
                .ToPageAsyncV2(request.page, request.limit);

            return result;
        }

        /// <summary>
        /// 增量上传
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous]
        public async Task<SyncAppNotesDto> PostPushAsync(SyncAppNotesDto dto)
        {
            var token = _JwtHolder.GetToken();
            var time = TimeUtils.GetUnixTime();

            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.nas_id))
            {
                await CreateContacts(token, dto, time);
                return dto;
            }

            var dao = await _SqlClient.Queryable<ScmSysContactsTerminalDao>().FirstAsync(a => a.id == dto.nas_id);
            // 情况2：nas_id 存在但服务端找不到 → 已被删除，通知客户端
            if (dao == null)
            {
                dto.sync_result = NasSyncResultEnum.NotFound;
                return dto;
            }

            // 情况3：基线一致 → 无冲突
            if (dto.last_sync_time == dao.modify_time)
            {
                await UpdateContacts(dto, dao, time);
                return dto;
            }

            // 情况4：基线不一致 → 整体 LWW
            if (dto.modify_time > dao.modify_time)
            {
                await UpdateContacts(dto, dao, time);
                return dto;
            }

            // 服务端更新 → 拒绝客户端，下发服务端版本
            var contactsDao = await _SqlClient.Queryable<ScmSysNotesDao>().FirstAsync(a => a.id == dao.sys_id);
            dto = contactsDao.Adapt(dto);
            dto.os_params = dao.os_params;
            dto.last_sync_time = dao.modify_time;
            dto.sync_result = NasSyncResultEnum.Rejected;
            return dto;
        }

        private async Task UpdateContacts(SyncAppNotesDto dto, ScmSysContactsTerminalDao dao, long time)
        {
            var contactsDao = await _SqlClient.Queryable<ScmSysNotesDao>().FirstAsync(a => a.id == dao.sys_id);
            if (contactsDao == null)
            {
                contactsDao = new ScmSysNotesDao();
            }
            contactsDao = dto.Adapt(contactsDao);
            contactsDao.modify_time = time;
            await _SqlClient.UpdateAsync(contactsDao);

            dao.os_params = dto.os_params;
            dao.modify_time = contactsDao.modify_time;
            await _SqlClient.UpdateAsync(dao);

            dto.last_sync_time = dao.modify_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }

        private async Task CreateContacts(ScmToken token, SyncAppNotesDto dto, long time)
        {
            var contactsDao = dto.Adapt<ScmSysNotesDao>();
            contactsDao.modify_time = time;
            await _SqlClient.InsertAsync(contactsDao);

            var dao = new ScmSysContactsTerminalDao();
            dao.sys_id = contactsDao.id;
            dao.terminal_id = token.terminal_id;
            dao.os_params = dto.os_params;
            dao.modify_time = contactsDao.modify_time;
            dao.row_delete = ScmRowDeleteEnum.No;
            await _SqlClient.InsertAsync(dao);

            dto.nas_id = dao.id;
            dto.last_sync_time = dao.modify_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }
    }
}
