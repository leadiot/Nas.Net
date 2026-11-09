using Com.Scm.Mqtt;
using Com.Scm.Nas.Cfg;
using Com.Scm.Nas.Cfg.Dvo;
using Com.Scm.Nas.Res.Device.Dvo;
using Com.Scm.Nas.Res.Device.Rnr;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Ur;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Res.Device
{
    /// <summary>
    /// 设备服务
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasResDeviceService : ApiService
    {
        protected readonly IJwtTokenHolder _jwtHolder;
        protected readonly IMqttPublisher _Publisher;

        public NasResDeviceService(ISqlSugarClient sqlClient,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher)
        {
            _SqlClient = sqlClient;
            _jwtHolder = jwtHolder;
            _ResHolder = resHolder;
            _Publisher = publisher;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<ScmUrTerminalDvo>> GetTerminalListAsync(ScmSearchRequest request)
        {
            var result = await _SqlClient.Queryable<ScmUrTerminalDao>()
                .Where(a => a.row_status == Com.Scm.Enums.ScmRowStatusEnum.Enabled)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.names.Contains(request.key))
                .OrderBy(a => a.names)
                .Select<ScmUrTerminalDvo>()
                .ToListAsync();

            Prepare(result);
            return result;
        }

        /// <summary>
        /// 查询指定设备的同步目录
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasCfgFolderDvo>> GetFolderListAsync(SearchRequest request)
        {
            var result = await _SqlClient.Queryable<NasCfgFolderDao>()
                .Where(a => a.row_status == Com.Scm.Enums.ScmRowStatusEnum.Enabled && a.terminal_id == request.terminal_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .OrderBy(m => m.id)
                .Select<NasCfgFolderDvo>()
                .ToListAsync();

            Prepare(result);
            return result;
        }
    }
}
