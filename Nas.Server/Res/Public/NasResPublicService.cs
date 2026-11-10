using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Mqtt;
using Com.Scm.Nas.Res.File.Dvo;
using Com.Scm.Nas.Res.File.Rnr;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Res.Public
{
    /// <summary>
    /// 公共目录服务
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasResPublicService : ApiService
    {
        protected readonly SugarRepository<NasResFileDao> _thisRepository;
        protected readonly IJwtTokenHolder _jwtHolder;
        protected readonly IMqttPublisher _Publisher;

        public NasResPublicService(SugarRepository<NasResFileDao> thisRepository,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher)
        {
            _thisRepository = thisRepository;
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

            if (!IsNormalId(request.dir_id))
            {
                request.dir_id = GetRootDirId();
            }

            var result = await _thisRepository.AsQueryable()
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

            Prepare(result.Items);
            return result;
        }

        protected long GetRootDirId()
        {
            var path = NasEnv.PathPublic;
            var dao = _thisRepository.AsQueryable()
                .Where(a => a.path == path)
                .First();

            return dao != null ? dao.id : 0;
        }
    }
}