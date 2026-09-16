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
    [AllowAnonymous]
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

            var daoResult = await _SqlClient.Queryable<ScmSysNotesTerminalDao, ScmSysNotesDao>((a, b) => a.sys_id == b.id)
                .Where((a, b) => a.terminal_id == token.terminal_id && a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(request.time > 0, (a, b) => a.sync_time > request.time)
                .OrderBy((a, b) => a.sync_time, OrderByType.Desc)
                .OrderBy((a, b) => a.id, OrderByType.Asc)
                .Select<ScmSysNotesDao>()
                .ToPageAsyncV2(request.page, request.limit);

            var dvoResult = new ScmPageResultDto<SyncAppNotesDto>();
            dvoResult.TotalPages = daoResult.TotalPages;
            dvoResult.TotalItems = daoResult.TotalItems;

            var items = new List<SyncAppNotesDto>();
            foreach (var dao in daoResult.Items)
            {
                ReadFile(dao);

                var dto = dao.Clone<SyncAppNotesDto>();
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
        public async Task<SyncAppNotesDto> PostPushAsync(SyncAppNotesDto dto)
        {
            var token = _JwtHolder.GetToken();
            var time = TimeUtils.GetUnixTime();

            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.nas_id))
            {
                await CreateNotes(token, dto, time);
                return dto;
            }

            var cfgDao = await _SqlClient.Queryable<ScmSysNotesTerminalDao>().FirstAsync(a => a.id == dto.nas_id);
            // 情况2：nas_id 存在但服务端找不到 → 已被删除，通知客户端
            if (cfgDao == null)
            {
                dto.sync_result = NasSyncResultEnum.NotFound;
                return dto;
            }

            // 情况3：基线一致 → 无冲突
            if (dto.sync_time == cfgDao.sync_time)
            {
                await UpdateNotes(dto, cfgDao, time);
                return dto;
            }

            // 情况4：基线不一致 → 整体 LWW
            if (dto.sync_time > cfgDao.sync_time)
            {
                await UpdateNotes(dto, cfgDao, time);
                return dto;
            }

            // 服务端更新 → 拒绝客户端，下发服务端版本
            var resDao = await _SqlClient.Queryable<ScmSysNotesDao>().FirstAsync(a => a.id == cfgDao.sys_id);
            dto = resDao.Adapt(dto);
            dto.os_params = cfgDao.os_params;

            dto.nas_id = cfgDao.id;
            dto.sync_time = cfgDao.sync_time;
            dto.sync_result = NasSyncResultEnum.Rejected;
            return dto;
        }

        private async Task UpdateNotes(SyncAppNotesDto dto, ScmSysNotesTerminalDao cfgDao, long time)
        {
            var resDao = await _SqlClient.Queryable<ScmSysNotesDao>().FirstAsync(a => a.id == cfgDao.sys_id);
            if (resDao == null)
            {
                resDao = new ScmSysNotesDao();
            }
            resDao = dto.Adapt(resDao);
            resDao.sync_time = time;
            await _SqlClient.UpdateAsync(resDao);

            cfgDao.os_params = dto.os_params;
            cfgDao.row_delete = dto.row_delete;
            cfgDao.sync_time = resDao.sync_time;
            await _SqlClient.UpdateAsync(cfgDao);

            dto.nas_id = cfgDao.id;
            dto.sync_time = cfgDao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }

        private async Task CreateNotes(ScmToken token, SyncAppNotesDto dto, long time)
        {
            var resDao = dto.Adapt<ScmSysNotesDao>();
            resDao.sync_time = time;
            resDao.user_id = token.user_id;
            resDao.terminal_id = token.terminal_id;
            resDao.row_delete = ScmRowDeleteEnum.No;
            await _SqlClient.InsertAsync(resDao);

            var cfgDao = new ScmSysNotesTerminalDao();
            cfgDao.sys_id = resDao.id;
            cfgDao.res_id = dto.res_id;
            cfgDao.os_params = dto.os_params;
            cfgDao.terminal_id = token.terminal_id;
            cfgDao.sync_time = resDao.sync_time;
            cfgDao.row_delete = ScmRowDeleteEnum.No;
            await _SqlClient.InsertAsync(cfgDao);

            dto.nas_id = cfgDao.id;
            dto.sync_time = cfgDao.sync_time;
            dto.sync_result = NasSyncResultEnum.Accepted;
        }

        private void ReadFile(ScmSysNotesDao dao)
        {
            if (dao.files < 1)
            {
                return;
            }

            dao.content = _EnvConfig.ReadFile(ScmSysNotesDao.FOLDER_NAME, dao.GetFileName());
        }
    }
}
