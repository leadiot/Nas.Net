using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Dvo;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Mqtt;
using Com.Scm.Nas.App.Contacts.Dvo;
using Com.Scm.Nas.Res.File.Dvo;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;

namespace Com.Scm.Nas.App.Contacts
{
    /// <summary>
    /// 通讯录
    /// </summary>
    [ApiExplorerSettings(GroupName = "Nas")]
    public class NasAppContactsService : ApiService
    {
        protected readonly SugarRepository<NasAppContactsDao> _thisRepository;
        protected readonly IJwtTokenHolder _jwtHolder;
        protected readonly IMqttPublisher _Publisher;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="thisRepository"></param>
        public NasAppContactsService(SugarRepository<NasAppContactsDao> thisRepository,
            ISqlSugarClient sqlClient,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher)
        {
            _thisRepository = thisRepository;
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
        public async Task<ScmPageResultDto<NasAppContactsDvo>> GetPagesAsync(SearchRequest request)
        {
            if (!IsNormalId(request.dir_id))
            {
                request.dir_id = GetRootDirId();
            }

            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_delete == ScmRowDeleteEnum.No)
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                //.WhereIF(IsValidId(request.option_id), a => a.option_id == request.option_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasAppContactsDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            Prepare(result.Items);
            return result;
        }

        protected virtual long GetRootDirId()
        {
            return NasEnv.DEF_SERVER_DIR_ID;
        }

        /// <summary>
        /// 查询所有
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<List<NasAppContactsDvo>> GetListAsync(SearchRequest request)
        {
            if (!IsNormalId(request.dir_id))
            {
                request.dir_id = GetRootDirId();
            }

            var result = await _thisRepository.AsQueryable()
                .Where(a => a.row_status == ScmRowStatusEnum.Enabled && a.row_delete == ScmRowDeleteEnum.No)
                //.WhereIF(IsNormalId(request.folder_id), a => a.folder_id == request.folder_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasAppContactsDvo>()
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
        public async Task<NasAppContactsDto> GetAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppContactsDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 查看读取
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [HttpGet("{id}")]
        public async Task<NasAppContactsDvo> GetViewAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppContactsDvo>()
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
        public async Task<NasAppContactsDto> GetEditAsync(long id)
        {
            return await _thisRepository
                .AsQueryable()
                .Where(a => a.id == id)
                .Select<NasAppContactsDto>()
                .FirstAsync();
        }

        /// <summary>
        /// 添加
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> AddAsync(NasAppContactsDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.name == model.name);
            if (dao != null)
            {
                throw new BusinessException("已存在相同名称的文档！");
            }

            dao = model.Adapt<NasAppContactsDao>();
            dao.modify_time = TimeUtils.GetUnixTime();

            var result = await _thisRepository.InsertAsync(dao);

            //await AddCreateLog(dao, parentDao.user_id);

            return result;
        }

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<bool> UpdateAsync(NasAppContactsDto model)
        {
            var dao = await _thisRepository.GetFirstAsync(a => a.name == model.name);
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
            dao.modify_time = TimeUtils.GetUnixTime();
            var result = await _thisRepository.UpdateAsync(dao);

            //await AddRenameLog(dao, parentDao.user_id, src);

            return result;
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
            var token = _jwtHolder.GetToken();

            var idList = ids.ToListLong();
            var daoList = await _thisRepository.GetListAsync(a => idList.Contains(a.id));
            //await AddDeleteLog(daoList, token.user_id);

            return await DeleteRecord(_thisRepository, ids.ToListLong());
        }
    }
}
