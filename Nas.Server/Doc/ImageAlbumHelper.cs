using Com.Scm.Nas.Doc.Image.Dvo;
using Com.Scm.Nas.Res;
using SqlSugar;

namespace Com.Scm.Nas.Doc
{
    /// <summary>
    /// 相册多维度查询公共逻辑
    /// </summary>
    public static class ImageAlbumHelper
    {
        /// <summary>
        /// 按资源ID批量回填图片所属目录ID（nas_res_file.dir_id），供客户端打开图片浏览时定位目录
        /// </summary>
        /// <param name="sqlClient"></param>
        /// <param name="items"></param>
        /// <returns></returns>
        public static async Task FillDirIdAsync(ISqlSugarClient sqlClient, List<NasDocImageDvo> items)
        {
            if (items == null || items.Count == 0)
            {
                return;
            }

            var resIds = items.Where(a => a.res_id > 0).Select(a => a.res_id).Distinct().ToList();
            if (resIds.Count == 0)
            {
                return;
            }

            var dirMap = await sqlClient.Queryable<NasResFileDao>()
                .Where(a => resIds.Contains(a.id))
                .Select(a => new { a.id, a.dir_id })
                .ToListAsync();

            foreach (var item in items)
            {
                var res = dirMap.FirstOrDefault(a => a.id == item.res_id);
                if (res != null)
                {
                    item.dir_id = res.dir_id;
                }
            }
        }
    }
}
