using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Nas.Doc.Image.Dvo;
using Com.Scm.Nas.Image;
using Com.Scm.Service;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Com.Scm.Nas.Doc.Image
{
    [ApiExplorerSettings(GroupName = "v1")]
    public class NasDocImageService : ApiService
    {
        protected readonly SugarRepository<NasDocImageDao> _thisRepository;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasDocImageService(SugarRepository<NasDocImageDao> thisRepository,
            IResHolder resHolder)
        {
            _thisRepository = thisRepository;
            _ResHolder = resHolder;
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasDocImageDvo>> GetPagesAsync(SearchRequest request)
        {
            var time = TextUtils.IsDate(request.start_date) ? Convert.ToDateTime(request.start_date) : DateTime.Now.AddDays(-30);
            var startTime = TimeUtils.GetUnixTime(time.ToUniversalTime());

            var endTime = 0L;
            if (TextUtils.IsDate(request.end_date))
            {
                time = Convert.ToDateTime(request.end_date);
                endTime = TimeUtils.GetUnixTime(time.ToUniversalTime());
            }

            var prop = request.prop?.ToLower();
            var orderBy = request.order?.ToLower() == "asc" ? SqlSugar.OrderByType.Asc : SqlSugar.OrderByType.Desc;

            var result = await _thisRepository.AsQueryable()
                .Where(a => a.create_time >= startTime)
                .WhereIF(endTime > 0, a => a.create_time <= endTime)
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .WhereIF(request.formats != null && request.formats.Count > 0, a => request.formats.Contains(a.format))
                .WhereIF(request.ratios != null && request.ratios.Count > 0, a => request.ratios.Contains(a.ratio))
                .WhereIF(request.from_size > 0, a => a.size >= request.from_size)
                .WhereIF(request.to_size > request.from_size, a => a.size <= request.to_size)
                .OrderByIF(prop == "create_time", a => a.create_time, orderBy)
                .OrderByIF(prop == "shoot_time", a => a.shoot_time, orderBy)
                .OrderByIF(prop == "name", a => a.name, orderBy)
                .OrderByIF(prop == "size", a => a.size, orderBy)
                .Select<NasDocImageDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            Prepare(result.Items);
            return result;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasDocImageDvo>> GetListAsync(SearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .Select<NasDocImageDvo>()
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
        public async Task<NasDocImageDto> GetAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 查看读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageDvo> GetViewAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageDvo>()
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
                .Select(a => new ResOptionDvo { id = a.id, label = a.name, value = a.id })
                .ToListAsync();

            return result;
        }

        /// <summary>
        /// 编辑读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageDto> GetEditAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> AddAsync(NasDocImageDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.name == model.name);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的标签！");
            }

            dao = model.Adapt<NasDocImageDao>();

            return await _thisRepository.InsertAsync(dao);
        }

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAsync(NasDocImageDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.name == model.name && a.id != model.id);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的标签！");
            }

            dao = await _thisRepository.GetByIdAsync(model.id);
            if (dao == null)
            {
                throw new BusinessException("无效的标签！");
            }

            dao = model.Adapt(dao);
            return await _thisRepository.UpdateAsync(dao);
        }

        /// <summary>
        /// 批量更新状态
        /// </summary>
        /// <param name="param">逗号分隔</param>
        /// <returns></returns>
        public async Task<int> StatusAsync(ScmChangeStatusRequest param)
        {
            return await UpdateStatus(_thisRepository, param.ids, param.status);
        }

        /// <summary>
        /// 批量删除记录
        /// </summary>
        /// <param name="ids">逗号分隔</param>
        /// <returns></returns>
        [HttpDelete]
        public async Task<int> DeleteAsync(string ids)
        {
            var idList = ids.ToListLong();
            var daoList = await _thisRepository.GetListAsync(a => idList.Contains(a.id));

            return await DeleteRecord(_thisRepository, ids.ToListLong());
        }
    }
}