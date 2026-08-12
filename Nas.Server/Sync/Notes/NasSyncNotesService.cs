using Com.Scm.Config;
using Com.Scm.Dto;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using SqlSugar;

namespace Com.Scm.Nas.Sync.Notes
{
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
        public async Task<ScmPageResultDto<string>> GetPagesAsync()
        {
            return null;
        }

        /// <summary>
        /// 增量上传
        /// </summary>
        /// <returns></returns>
        public async Task<NasSyncResult> PostSyncAsync(SyncAppNotesDto dto)
        {
            // 情况1：nas_id 为空 → 新建
            if (!ScmUtils.IsValidId(dto.nas_id))
            {
                var notesDao = dto.Adapt<SyncAppNotesDao>();
                await _SqlClient.InsertAsync(notesDao);
                dto.nas_id = notesDao.id;
                dto.last_sync_time = notesDao.update_time;
                return NasSyncResult.Accepted(notesDao);
            }

            var dao = await _SqlClient.Queryable<SyncAppNotesDao>().FirstAsync(a => a.id == dto.nas_id);
            if (dao == null)
            {
                // nas_id 存在但服务端找不到 → 已被删除，通知客户端
                return NasSyncResult.NotFound();
            }

            // 情况2：基线一致 → 无冲突
            if (dto.last_sync_time == dao.update_time)
            {
                dao = dto.Adapt(dao);
                await _SqlClient.UpdateAsync(dao);
                return NasSyncResult.Accepted(dao);
            }

            // 情况3：基线不一致 → 整体 LWW
            if (dto.modify_time > dao.modify_time)
            {
                dao = dto.Adapt(dao);
                await _SqlClient.UpdateAsync(dao);
                return NasSyncResult.Accepted(dao);
            }

            // 服务端更新 → 拒绝客户端，下发服务端版本
            return NasSyncResult.Rejected(dao);
        }
    }
}
