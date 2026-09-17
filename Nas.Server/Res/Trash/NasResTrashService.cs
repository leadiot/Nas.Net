using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Mqtt;
using Com.Scm.Nas.Res.File;
using Com.Scm.Nas.Res.File.Dvo;
using Com.Scm.Token;
using Com.Scm.Utils;
using SqlSugar;

namespace Com.Scm.Nas.Res.Trash
{
    public class NasResTrashService : NasResFileService
    {
        public NasResTrashService(SugarRepository<NasResFileDao> thisRepository,
            ISqlSugarClient sqlClient,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher)
            : base(thisRepository, sqlClient, jwtHolder, resHolder, publisher)
        {
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public new async Task<ScmPageResultDto<NasResFileDvo>> GetPagesAsync(SearchRequest request)
        {
            if (!IsNormalId(request.dir_id))
            {
                request.dir_id = GetRootDirId();
            }

            var result = await _thisRepository.AsQueryable()
                .Where(a => a.s_delete == ScmBoolEnum.True)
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
    }
}
