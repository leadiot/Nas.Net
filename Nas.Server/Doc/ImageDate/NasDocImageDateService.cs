using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Exceptions;
using Com.Scm.Nas.Doc.Image;
using Com.Scm.Nas.Doc.Image.Dvo;
using Com.Scm.Nas.Doc.ImageDate.Dvo;
using Com.Scm.Nas.Doc.ImageDate.Rnr;
using Com.Scm.Service;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;

namespace Com.Scm.Nas.Doc.ImageDate
{
    public class NasDocImageDateService : ApiService
    {
        protected readonly SugarRepository<NasDocImageDateDao> _thisRepository;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasDocImageDateService(SugarRepository<NasDocImageDateDao> thisRepository)
        {
            _thisRepository = thisRepository;
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasDocImageDateDvo>> GetPagesAsync(ScmSearchPageRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == Enums.ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.date, SqlSugar.OrderByType.Desc)
                .Select<NasDocImageDateDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            return result;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasDocImageDateDvo>> GetListAsync(ScmSearchPageRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == Enums.ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.date, SqlSugar.OrderByType.Desc)
                .Select<NasDocImageDateDvo>()
                .ToListAsync();

            return result;
        }

        /// <summary>
        /// 获取图片列表
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasDocImageDvo>> GetImagesAsync(SearchImageRequest request)
        {
            return null;
        }

        public async Task<List<ResOptionDvo>> GetOptionAsync()
        {
            return await _thisRepository.AsQueryable()
                .Where(a => a.qty != 0)
                .Select(a => new ResOptionDvo { id = a.id, label = a.date, value = a.id })
                .ToListAsync();
        }

        /// <summary>
        /// 根据主键查询
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageDateDto> GetAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageDateDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 查看读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageDateDvo> GetViewAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageDateDvo>()
                .FirstAsync();
        }

        /// <summary>
        /// 编辑读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageDateDto> GetEditAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageDateDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> AddAsync(NasDocImageDateDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.date == model.date);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的标签！");
            }

            dao = model.Adapt<NasDocImageDateDao>();

            return await _thisRepository.InsertAsync(dao);
        }

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAsync(NasDocImageDateDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.date == model.date && a.id != model.id);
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
            var idList = ids.ToListLong();
            var daoList = await _thisRepository.GetListAsync(a => idList.Contains(a.id));

            return await DeleteRecordAsync(_thisRepository, ids.ToListLong());
        }
    }
}
