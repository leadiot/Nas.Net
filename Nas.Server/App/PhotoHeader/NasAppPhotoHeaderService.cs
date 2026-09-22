using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Nas.App;
using Com.Scm.Nas.App.PhotoHeader.Dvo;
using Com.Scm.Nas.App.PhotoHeader.Rnr;
using Com.Scm.Nas.Doc;
using Com.Scm.Nas.Image;
using Com.Scm.Service;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.App.PhotoHeader
{
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasAppPhotoHeaderService : ApiService
    {
        protected readonly SugarRepository<NasAppPhotoHeaderDao> _thisRepository;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasAppPhotoHeaderService(SugarRepository<NasAppPhotoHeaderDao> thisRepository,
            ISqlSugarClient sqlClient,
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
        public async Task<ScmPageResultDto<NasAppPhotoHeaderDvo>> GetPagesAsync(SearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                //.WhereIF(IsValidId(request.option_id), a => a.option_id == request.option_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.namec.Contains(request.key))
                .OrderBy(a => a.namec, OrderByType.Asc)
                .Select<NasAppPhotoHeaderDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            Prepare(result.Items);
            return result;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasAppPhotoHeaderDvo>> GetListAsync(SearchRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                //.WhereIF(IsNormalId(request.folder_id), a => a.folder_id == request.folder_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.namec.Contains(request.key))
                .OrderBy(a => a.id, OrderByType.Asc)
                .Select<NasAppPhotoHeaderDvo>()
                .ToListAsync();

            Prepare(result);
            return result;
        }

        /// <summary>
        /// 获取指定相册分类下的图片列表（按拍摄时间倒序，去重）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<Doc.Image.Dvo.NasDocImageDvo>> GetImagesAsync(SearchRequest request)
        {
            var resIds = await _SqlClient.Queryable<NasAppPhotoDetailDao>()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled && a.header_id == request.id)
                .Select(a => a.res_id)
                .Distinct()
                .ToListAsync();
            if (resIds.Count == 0)
            {
                return new ScmPageResultDto<Doc.Image.Dvo.NasDocImageDvo>();
            }

            var result = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled && resIds.Contains(a.res_id))
                .OrderBy(a => a.shoot_time, OrderByType.Desc)
                .Select<Doc.Image.Dvo.NasDocImageDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            await ImageAlbumHelper.FillDirIdAsync(_SqlClient, result.Items);
            return result;
        }

        /// <summary>
        /// 根据主键查询
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppPhotoHeaderDto> GetAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppPhotoHeaderDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 查看读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppPhotoHeaderDvo> GetViewAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppPhotoHeaderDvo>()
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
        /// 编辑读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppPhotoHeaderDto> GetEditAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppPhotoHeaderDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<NasAppPhotoHeaderDto> AddAsync(NasAppPhotoHeaderDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.namec == model.namec);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的音乐列表！");
            }

            dao = model.Adapt<NasAppPhotoHeaderDao>();

            var result = await _thisRepository.InsertAsync(dao);

            return dao.Clone<NasAppPhotoHeaderDto>();
        }

        /// <summary>
        /// 更名
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<NasAppPhotoHeaderDto> UpdateAsync(NasAppPhotoHeaderDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.namec == model.namec && a.id != model.id);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的音乐列表！");
            }

            dao = await _thisRepository.GetByIdAsync(model.id);
            if (dao == null)
            {
                throw new BusinessException("无效的音乐列表！");
            }

            // 更名接口仅更新名称，避免整对象覆盖将未提交字段重置为默认值
            dao.namec = model.namec;
            var result = await _thisRepository.UpdateAsync(dao);

            return dao.Clone<NasAppPhotoHeaderDto>();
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
