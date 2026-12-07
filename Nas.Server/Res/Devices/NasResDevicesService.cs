using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Mqtt;
using Com.Scm.Nas.Res.Device.Dvo;
using Com.Scm.Nas.Res.File.Dvo;
using Com.Scm.Nas.Res.File.Rnr;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Ur;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Res.Device
{
    /// <summary>
    /// 设备服务
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasResDevicesService : ApiService
    {
        protected readonly IJwtTokenHolder _jwtHolder;
        protected readonly IMqttPublisher _Publisher;

        public NasResDevicesService(ISqlSugarClient sqlClient,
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
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasResFileDvo>> GetPagesAsync(SearchRequest request)
        {
            var token = _jwtHolder.GetToken();

            var isFirst = false;
            if (!IsNormalId(request.dir_id))
            {
                request.dir_id = GetRootDirId();
                isFirst = true;
            }

            var result = await _SqlClient.Queryable<NasResFileDao>()
                .Where(a => a.user_id == token.user_id && a.is_delete == ScmBoolEnum.False)
                .WhereIF(request.opt == File.Rnr.SearchOption.ByDir, a => a.dir_id == request.dir_id)
                .WhereIF(request.opt == File.Rnr.SearchOption.ByKind, a => a.kind == request.kind)
                .WhereIF(request.opt == File.Rnr.SearchOption.ByPath, a => a.path == request.path)
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                //.WhereIF(IsValidId(request.option_id), a => a.option_id == request.option_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .OrderBy(a => a.type, OrderByType.Asc)
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasResFileDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            if (isFirst)
            {
                var terminalList = await _SqlClient.Queryable<ScmUrTerminalDao>()
                    .Where(a => a.row_status == Com.Scm.Enums.ScmRowStatusEnum.Enabled)
                    .WhereIF(!string.IsNullOrEmpty(request.key), a => a.names.Contains(request.key))
                    .OrderBy(a => a.names)
                    .Select(a => new NasResFileDvo() { id = a.id, name = a.names })
                    .ToPageAsyncV2(request.page, request.limit);

                var folderList = await _SqlClient.Queryable<NasResFileDao>()
                    .Where(a => a.user_id == token.user_id && a.is_delete == ScmBoolEnum.False && a.dir_id == request.dir_id)
                    .ToListAsync();

                foreach (var item in terminalList.Items)
                {
                    var folderDao = folderList.Find(a => a.name == item.name);
                    if (folderDao == null)
                    {
                        continue;
                    }
                    folderDao.kind = ScmFileKindEnum.Device;
                    folderDao.label = item.label;
                    folderDao.Clone(item);
                }
            }

            Prepare(result.Items);
            return result;
        }

        protected long GetRootDirId()
        {
            var path = NasEnv.PathDevices;
            var dao = _SqlClient.Queryable<NasResFileDao>()
                .Where(a => a.path == path)
                .First();

            return dao != null ? dao.id : 0;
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
    }
}
