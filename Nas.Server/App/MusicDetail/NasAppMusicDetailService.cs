using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Nas.App.AudioDetail.Dvo;
using Com.Scm.Nas.App.AudioDetail.Rnr;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.App.AudioDetail
{
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasAppMusicDetailService : ApiService
    {
        protected readonly SugarRepository<NasAppMusicDetailDao> _thisRepository;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasAppMusicDetailService(SugarRepository<NasAppMusicDetailDao> thisRepository,
            ISqlSugarClient sqlClient,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder)
        {
            _thisRepository = thisRepository;
            _SqlClient = sqlClient;
            _ResHolder = resHolder;
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasAppMusicDetailDvo>> GetPagesAsync(SearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                .WhereIF(request.header_id > 0, a => a.header_id == request.header_id)
                //.WhereIF(IsValidId(request.option_id), a => a.option_id == request.option_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.namec.Contains(request.key))
                .OrderBy(a => a.namec, OrderByType.Asc)
                .Select<NasAppMusicDetailDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            Prepare(result.Items);
            return result;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasAppMusicDetailDvo>> GetListAsync(SearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(request.header_id > 0, a => a.header_id == request.header_id)
                //.WhereIF(IsNormalId(request.folder_id), a => a.folder_id == request.folder_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.namec.Contains(request.key))
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select<NasAppMusicDetailDvo>()
                .ToListAsync();

            Prepare(result);
            return result;
        }

        /// <summary>
        /// 根据主键查询
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppMusicDetailDto> GetAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppMusicDetailDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 查看读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppMusicDetailDvo> GetViewAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppMusicDetailDvo>()
                .FirstAsync();
        }

        /// <summary>
        /// 下拉列表
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<ResOptionDvo>> GetOptionAsync(ScmSearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.id)
                .Select(a => new ResOptionDvo { id = a.id, label = a.namec, value = a.id })
                .ToListAsync();

            return result;
        }

        /// <summary>
        /// 获取指定资源的收藏列表
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public async Task<List<NasAppMusicDetailDto>> GetFavoriteAsync(long id)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled && a.res_id == id)
                .Select<NasAppMusicDetailDto>()
                .ToListAsync();

            return result;
        }

        /// <summary>
        /// 编辑读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppMusicDetailDto> GetEditAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppMusicDetailDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<NasAppMusicDetailDto> AddAsync(NasAppMusicDetailDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.res_id == model.res_id && a.header_id == model.header_id);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的音乐！");
            }

            dao = model.Adapt<NasAppMusicDetailDao>();

            var result = await _thisRepository.InsertAsync(dao);

            return dao.Clone<NasAppMusicDetailDto>();
        }

        /// <summary>
        /// 更名
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<NasAppMusicDetailDto> UpdateAsync(NasAppMusicDetailDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.res_id == model.res_id && a.header_id == model.header_id && a.id != model.id);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的音乐！");
            }

            dao = await _thisRepository.GetByIdAsync(model.id);
            if (dao == null)
            {
                throw new BusinessException("无效的音乐！");
            }

            dao = model.Adapt(dao);
            var result = await _thisRepository.UpdateAsync(dao);

            return dao.Clone<NasAppMusicDetailDto>();
        }

        /// <summary>
        /// 批量更新状态
        /// </summary>
        /// <param name="param">逗号分隔</param>
        /// <returns></returns>
        public async Task<int> StatusAsync(ScmChangeStatusRequest param)
        {
            return await UpdateStatusAsync(_thisRepository, param.ids, param.status);
        }

        /// <summary>
        /// 批量删除记录
        /// </summary>
        /// <param name="ids">逗号分隔</param>
        /// <returns></returns>
        [HttpDelete]
        public async Task<int> DeleteAsync(string ids)
        {
            return await DeleteRecordAsync(_thisRepository, ids.ToListLong());
        }
    }
}
