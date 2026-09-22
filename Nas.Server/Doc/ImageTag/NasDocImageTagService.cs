using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Nas.Doc.Image;
using Com.Scm.Nas.Doc.Image.Dvo;
using Com.Scm.Nas.Doc.ImageTag.Dvo;
using Com.Scm.Nas.Doc.ImageTag.Rnr;
using Com.Scm.Nas.Image;
using Com.Scm.Nas.Res;
using Com.Scm.Service;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Doc.ImageTag
{
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasDocImageTagService : ApiService
    {
        protected readonly SugarRepository<NasDocImageTagDao> _thisRepository;

        /// <summary>
        ///
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasDocImageTagService(SugarRepository<NasDocImageTagDao> thisRepository,
            ISqlSugarClient sqlClient)
        {
            _thisRepository = thisRepository;
            _SqlClient = sqlClient;
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasDocImageTagDvo>> GetPagesAsync(ScmSearchPageRequest request)
        {
            // 标签表每图每标签一行，列表按标签名聚合后返回（id 取该名称下最大记录ID）
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.namec.Contains(request.key))
                .GroupBy(a => a.namec)
                .Select(a => new NasDocImageTagDvo
                {
                    id = SqlFunc.AggregateMax(a.id),
                    namec = a.namec,
                    qty = SqlFunc.AggregateCount(a.id)
                })
                .OrderBy("qty DESC")
                .ToPageAsyncV2(request.page, request.limit);

            return result;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasDocImageTagDvo>> GetListAsync(ScmSearchPageRequest request)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.namec.Contains(request.key))
                .GroupBy(a => a.namec)
                .Select(a => new NasDocImageTagDvo
                {
                    id = SqlFunc.AggregateMax(a.id),
                    namec = a.namec,
                    qty = SqlFunc.AggregateCount(a.id)
                })
                .OrderBy("qty DESC")
                .ToListAsync();

            return result;
        }

        /// <summary>
        /// 获取指定标签下的图片列表（按拍摄时间倒序，去重）
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasDocImageDvo>> GetImagesAsync(SearchImageRequest request)
        {
            // 列表返回的ID为同名标签中任一记录ID，需先取标签名，再按名称找出全部图片ID
            var tag = await _SqlClient.Queryable<NasDocImageTagDao>()
                .Where(a => a.id == request.id)
                .FirstAsync();
            if (tag == null || string.IsNullOrEmpty(tag.namec))
            {
                return new ScmPageResultDto<NasDocImageDvo>();
            }

            var imageIds = await _SqlClient.Queryable<NasDocImageTagDao>()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled && a.namec == tag.namec)
                .Select(a => a.image_id)
                .Distinct()
                .ToListAsync();
            if (imageIds.Count == 0)
            {
                return new ScmPageResultDto<NasDocImageDvo>();
            }

            var result = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled && imageIds.Contains(a.id))
                .OrderBy(a => a.shoot_time, OrderByType.Desc)
                .Select<NasDocImageDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            await ImageAlbumHelper.FillDirIdAsync(_SqlClient, result.Items);
            return result;
        }

        /// <summary>
        /// 根据图标ID查询所有标签
        /// </summary>
        /// <param name="imageId"></param>
        /// <returns></returns>
        [HttpGet("image/{imageId}")]
        public async Task<List<NasDocImageTagDvo>> GetListByImageAsync(long imageId)
        {
            var result = await _thisRepository.AsQueryable()
                .Where(a => a.image_id == imageId && a.row_status == ScmRowStatusEnum.Enabled)
                .Select<NasDocImageTagDvo>()
                .ToListAsync();
            return result;
        }

        /// <summary>
        /// 根据主键查询
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageTagDto> GetAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageTagDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 查看读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageTagDvo> GetViewAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageTagDvo>()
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
        public async Task<NasDocImageTagDto> GetEditAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasDocImageTagDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> AddAsync(NasDocImageTagDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.namec == model.namec);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的标签！");
            }

            dao = model.Adapt<NasDocImageTagDao>();

            return await _thisRepository.InsertAsync(dao);
        }

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAsync(NasDocImageTagDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.namec == model.namec && a.id != model.id);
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
