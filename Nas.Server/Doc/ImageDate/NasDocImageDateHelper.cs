using Com.Scm.Enums;
using Com.Scm.Nas.Doc.Image;
using Com.Scm.Utils;
using SqlSugar;

namespace Com.Scm.Nas.Doc.ImageDate
{
    /// <summary>
    /// nas_doc_image_date 表计数维护助手，负责在图片上传、删除、状态变更时精准维护月度计数
    /// </summary>
    public class NasDocImageDateHelper
    {
        private readonly ISqlSugarClient _sqlClient;

        public NasDocImageDateHelper(ISqlSugarClient sqlClient)
        {
            _sqlClient = sqlClient;
        }

        /// <summary>
        /// 递增指定月份的计数，若不存在则创建记录。返回日期记录的 id
        /// </summary>
        /// <param name="type">日期类型</param>
        /// <param name="time">时间</param>
        /// <returns>日期记录 id（可存入图片表的 shoot_date/change_date/create_date 字段）</returns>
        public async Task<long> IncrementAsync(NasImageDateEnum type, string date)
        {
            var dao = await _sqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.type == type && a.date == date && a.row_status == ScmRowStatusEnum.Enabled)
                .FirstAsync();

            if (dao == null)
            {
                dao = new NasDocImageDateDao
                {
                    type = type,
                    date = date,
                    qty = 1
                };
                dao.PrepareCreate(ScmEnv.DEFAULT_ID);
                await _sqlClient.Insertable(dao).ExecuteCommandAsync();
            }
            else
            {
                dao.qty += 1;
                dao.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _sqlClient.Updateable(dao).ExecuteCommandAsync();
            }

            return dao.id;
        }

        /// <summary>
        /// 递减指定日期记录的计数（不低于0）
        /// </summary>
        /// <param name="dateRecordId">nas_doc_image_date 记录的 id</param>
        public async Task DecrementAsync(long dateRecordId)
        {
            if (dateRecordId <= 0) return;

            var dao = await _sqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => a.id == dateRecordId)
                .FirstAsync();

            if (dao != null && dao.qty > 0)
            {
                dao.qty -= 1;
                dao.PrepareUpdate(ScmEnv.DEFAULT_ID);
                await _sqlClient.Updateable(dao).ExecuteCommandAsync();
            }
        }

        /// <summary>
        /// 批量递减计数（用于批量删除或禁用图片）
        /// </summary>
        /// <param name="dateRecordIds">图片表中存储的日期记录 id 列表（可含重复）</param>
        public async Task DecrementBatchAsync(IEnumerable<long> dateRecordIds)
        {
            var grouped = dateRecordIds.Where(id => id > 0)
                .GroupBy(id => id)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToList();

            if (grouped.Count == 0) return;

            var ids = grouped.Select(g => g.Id).ToList();
            var daoList = await _sqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => ids.Contains(a.id))
                .ToListAsync();

            foreach (var dao in daoList)
            {
                var decrement = grouped.First(g => g.Id == dao.id).Count;
                dao.qty = Math.Max(0, dao.qty - decrement);
                dao.PrepareUpdate(ScmEnv.DEFAULT_ID);
            }

            if (daoList.Count > 0)
            {
                await _sqlClient.Updateable(daoList).ExecuteCommandAsync();
            }
        }

        /// <summary>
        /// 批量递增计数（用于批量恢复/启用图片）
        /// </summary>
        /// <param name="dateRecordIds">图片表中存储的日期记录 id 列表（可含重复）</param>
        public async Task IncrementBatchAsync(IEnumerable<long> dateRecordIds)
        {
            var grouped = dateRecordIds.Where(id => id > 0)
                .GroupBy(id => id)
                .Select(g => new { Id = g.Key, Count = g.Count() })
                .ToList();

            if (grouped.Count == 0) return;

            var ids = grouped.Select(g => g.Id).ToList();
            var daoList = await _sqlClient.Queryable<NasDocImageDateDao>()
                .Where(a => ids.Contains(a.id))
                .ToListAsync();

            foreach (var dao in daoList)
            {
                var increment = grouped.First(g => g.Id == dao.id).Count;
                dao.qty += increment;
                dao.PrepareUpdate(ScmEnv.DEFAULT_ID);
            }

            if (daoList.Count > 0)
            {
                await _sqlClient.Updateable(daoList).ExecuteCommandAsync();
            }
        }

        public string GetFileDate(long time)
        {
            var date = TimeUtils.GetDateTime(time);
            return date.ToString("yyyy-MM");
        }

        public string GetFileDate(DateTime time)
        {
            return time.ToString("yyyy-MM");
        }
    }
}
