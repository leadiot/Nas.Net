using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Nas.App.AudioHeader.Dvo;
using Com.Scm.Nas.App.AudioHeader.Rnr;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.App.AudioHeader
{
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasAppAudioHeaderService : ApiService
    {
        protected readonly SugarRepository<NasAppAudioHeaderDao> _thisRepository;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasAppAudioHeaderService(SugarRepository<NasAppAudioHeaderDao> thisRepository,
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
        public async Task<ScmPageResultDto<NasAppAudioHeaderDvo>> GetPagesAsync(SearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                //.WhereIF(IsValidId(request.option_id), a => a.option_id == request.option_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.title.Contains(request.key))
                .OrderBy(a => a.title, OrderByType.Asc)
                .Select<NasAppAudioHeaderDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            Prepare(result.Items);
            return result;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasAppAudioHeaderDvo>> GetListAsync(SearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                //.WhereIF(IsNormalId(request.folder_id), a => a.folder_id == request.folder_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.title.Contains(request.key))
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select<NasAppAudioHeaderDvo>()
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
        public async Task<NasAppAudioHeaderDto> GetAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppAudioHeaderDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 查看读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppAudioHeaderDvo> GetViewAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppAudioHeaderDvo>()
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
                .Select(a => new ResOptionDvo { id = a.id, label = a.title, value = a.id })
                .ToListAsync();

            return result;
        }

        /// <summary>
        /// 编辑读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppAudioHeaderDto> GetEditAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppAudioHeaderDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> AddAsync(NasAppAudioHeaderDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.title == model.title);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的文档！");
            }

            dao = model.Adapt<NasAppAudioHeaderDao>();

            var result = await _thisRepository.InsertAsync(dao);

            return result;
        }

        /// <summary>
        /// 更名
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAsync(NasAppAudioHeaderDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.title == model.title && a.id != model.id);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的文档！");
            }

            dao = await _thisRepository.GetByIdAsync(model.id);
            if (dao == null)
            {
                throw new BusinessException("无效的文档！");
            }

            dao = model.Adapt(dao);
            var result = await _thisRepository.UpdateAsync(dao);

            return result;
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
