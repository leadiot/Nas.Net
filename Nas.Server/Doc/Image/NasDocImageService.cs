using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Nas.Doc.Image.Dvo;
using Com.Scm.Nas.Doc.ImageDate;
using Com.Scm.Nas.Image;
using Com.Scm.Service;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.Doc.Image
{
    [AllowAnonymous]
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasDocImageService : ApiService
    {
        private readonly NasDocImageDateHelper _dateHelper;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasDocImageService(ISqlSugarClient sqlClient,
            IResHolder resHolder)
        {
            _SqlClient = sqlClient;
            _ResHolder = resHolder;
            _dateHelper = new NasDocImageDateHelper(sqlClient);
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasDocImageDvo>> GetPagesAsync(SearchRequest request)
        {
            var date = request.start_date ?? "";
            var time = TextUtils.IsDate(date) ? Convert.ToDateTime(date) : DateTime.Now.AddDays(-30);
            var startTime = TimeUtils.GetUnixTime(time.ToUniversalTime());

            var endTime = 0L;
            date = request.end_date ?? "";
            if (TextUtils.IsDate(date))
            {
                time = Convert.ToDateTime(date);
                endTime = TimeUtils.GetUnixTime(time.ToUniversalTime());
            }

            var prop = request.prop?.ToLower();
            var orderBy = request.order?.ToLower() == "asc" ? SqlSugar.OrderByType.Asc : SqlSugar.OrderByType.Desc;

            var result = await _SqlClient.Queryable<NasDocImageDao>()
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                .WhereIF(request.cat != SearchRequest.SEARCH_CAT_ALL, a => a.create_time >= startTime)
                .WhereIF(request.cat != SearchRequest.SEARCH_CAT_ALL && endTime > 0, a => a.create_time <= endTime)
                .WhereIF(request.cat == SearchRequest.SEARCH_CAT_CREATE_DATE, a => a.create_date == request.cat_id)
                .WhereIF(request.cat == SearchRequest.SEARCH_CAT_CHANGE_DATE, a => a.change_date == request.cat_id)
                .WhereIF(request.cat == SearchRequest.SEARCH_CAT_SHOOT_DATE, a => a.shoot_date == request.cat_id)
                .WhereIF(request.ratios != null && request.ratios.Count > 0, a => request.ratios.Contains(a.ratio))
                .WhereIF(request.from_size > 0, a => a.size >= request.from_size)
                .WhereIF(request.to_size > request.from_size, a => a.size <= request.to_size)
                .WhereIF(request.formats != null && request.formats.Count > 0, a => request.formats.Contains(a.format))
                .WhereIF(request.colors != null && request.colors.Count > 0, a => SqlFunc.Subqueryable<NasDocImageColorDao>()
                    .Where(s => s.image_id == a.id && request.colors.Contains(s.hex)).Any())
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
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
            var result = await _SqlClient.Queryable<NasDocImageDao>()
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
            return await _SqlClient.Queryable<NasDocImageDao>()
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
            return await _SqlClient.Queryable<NasDocImageDao>()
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
            var result = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.id)
                .Select(a => new ResOptionDvo { id = a.id, label = a.name, value = a.id })
                .ToListAsync();

            return result;
        }

        /// <summary>
        /// 拍摄月度统计：按拍摄月份分组展示照片数量，并返回照片总数
        /// </summary>
        /// <returns>月度分组列表（按月份倒序）及照片总数</returns>
        /// <remarks>
        /// 直接查询预聚合的月度统计表（nas_doc_image_date），该表在图片分析时实时维护，
        /// 行数仅为月份数量级，避免每次全量扫描图片表。
        /// </remarks>
        public async Task<NasDocImageMonthResultDvo> GetMonthStatAsync()
        {
            var months = await _SqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == NasImageDateEnum.ShootDate && a.qty > 0 && a.row_status == ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.date, OrderByType.Desc)
                .Select(a => new NasDocImageMonthDvo { month = a.date, qty = a.qty })
                .ToListAsync();

            return new NasDocImageMonthResultDvo
            {
                total = months.Sum(a => a.qty),
                months = months
            };
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasDocImageCatDvo>> GetListCatAsync()
        {
            var catList = new List<NasDocImageCatDvo>();

            // 拍摄日期
            var shootTimeList = await _SqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == NasImageDateEnum.ShootDate && a.row_status == ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.date, OrderByType.Desc)
                .Select(a => new NasDocImageCatDvo() { id = a.id, name = a.date, qty = a.qty, code = SearchRequest.SEARCH_CAT_SHOOT_DATE })
                .ToListAsync();
            catList.Add(new NasDocImageCatDvo() { id = 1, code = SearchRequest.SEARCH_CAT_SHOOT_DATE, name = "拍摄日期", icon = "ms-camera", qty = shootTimeList.Sum(a => a.qty), children = shootTimeList });

            // 上传日期
            var createTimeList = await _SqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == NasImageDateEnum.CreateDate && a.row_status == ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.date, OrderByType.Desc)
                .Select(a => new NasDocImageCatDvo() { id = a.id, name = a.date, qty = a.qty, code = SearchRequest.SEARCH_CAT_CREATE_DATE })
                .ToListAsync();
            catList.Add(new NasDocImageCatDvo() { id = 2, code = SearchRequest.SEARCH_CAT_CREATE_DATE, name = "上传日期", icon = "ms-upload", qty = createTimeList.Sum(a => a.qty), children = createTimeList });

            // 修改日期
            //var changeTimeList = await _SqlClient.Queryable<NasDocImageDateDao>()
            //    .Where(a => a.type == NasImageDateEnum.ChangeDate && a.row_status == ScmRowStatusEnum.Enabled)
            //    .OrderBy(a => a.date, OrderByType.Desc)
            //    .Select(a => new NasDocImageCatDvo() { id = a.id, name = a.date, qty = a.qty, code = SearchRequest.SEARCH_CAT_CHANGE_DATE })
            //    .ToListAsync();
            //catList.Add(new NasDocImageCatDvo() { id = 3, code = SearchRequest.SEARCH_CAT_CHANGE_DATE, name = "修改日期", icon = "ms-edit", qty = changeTimeList.Sum(a => a.qty), children = changeTimeList });

            // 标签
            var tagList = await _SqlClient.Queryable<NasDocImageTagDao>()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled)
                .OrderBy(a => a.qty, OrderByType.Desc)
                .Take(10)
                .Select(a => new NasDocImageCatDvo { id = a.id, name = a.namec, qty = 0, code = SearchRequest.SEARCH_CAT_TAG })
                .ToListAsync();
            catList.Add(new NasDocImageCatDvo() { id = 4, code = SearchRequest.SEARCH_CAT_TAG, name = "标签", icon = "ms-label", qty = tagList.Sum(a => a.qty), children = tagList });

            return catList;
        }

        /// <summary>
        /// 编辑读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasDocImageDto> GetEditAsync(long id)
        {
            return await _SqlClient.Queryable<NasDocImageDao>()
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
            var dao = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.name == model.name)
                .FirstAsync();
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的标签！");
            }

            dao = model.Adapt<NasDocImageDao>();

            return await _SqlClient.InsertAsync(dao) > 0;
        }

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAsync(NasDocImageDto model)
        {
            var dao = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.name == model.name && a.id != model.id)
                .FirstAsync();
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的标签！");
            }

            dao = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => a.id == model.id)
                .FirstAsync();
            if (dao == null)
            {
                throw new BusinessException("无效的标签！");
            }

            dao = model.Adapt(dao);
            return await _SqlClient.UpdateAsync(dao) > 0;
        }

        /// <summary>
        /// 批量更新状态（启用/禁用时同步调整月度计数）
        /// </summary>
        /// <param name="param">逗号分隔</param>
        /// <returns></returns>
        public async Task<int> StatusAsync(ScmChangeStatusRequest param)
        {
            var idList = param.ids;

            // 只取状态实际会变化的图片，避免重复调整
            var images = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => idList.Contains(a.id) && a.row_status != param.status)
                .ToListAsync();

            var result = await UpdateStatusAsync<NasDocImageDao>(_SqlClient, param.ids, param.status);

            if (images.Count > 0)
            {
                if (param.status == ScmRowStatusEnum.Enabled)
                {
                    await _dateHelper.IncrementBatchAsync(images.Select(a => a.shoot_date));
                }
                else
                {
                    await _dateHelper.DecrementBatchAsync(images.Select(a => a.shoot_date));
                }
            }

            return result;
        }

        /// <summary>
        /// 批量删除记录（同步递减月度计数）
        /// </summary>
        /// <param name="ids">逗号分隔</param>
        /// <returns></returns>
        [HttpDelete]
        public async Task<int> DeleteAsync(string ids)
        {
            var idList = ids.ToListLong();
            var daoList = await _SqlClient.Queryable<NasDocImageDao>()
                .Where(a => idList.Contains(a.id))
                .ToListAsync();

            var result = await DeleteRecordAsync<NasDocImageDao>(_SqlClient, idList);

            // 递减被删除图片对应的拍摄月度计数
            await _dateHelper.DecrementBatchAsync(daoList.Select(a => a.shoot_date));

            return result;
        }
    }
}