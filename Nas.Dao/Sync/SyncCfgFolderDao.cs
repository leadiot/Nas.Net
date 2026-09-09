using Com.Scm.Dao;
using Com.Scm.Enums;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Cfg
{
    /// <summary>
    /// 同步目录
    /// </summary>
    [ScmTable(IsIgnore = true)]
    [SugarTable("nas_cfg_folder")]
    public class SyncCfgFolderDao : ScmDataDao
    {
        /// <summary>
        /// 用户ID
        /// </summary>
        [Required]
        public long user_id { get; set; }

        /// <summary>
        /// 终端ID
        /// </summary>
        [Required]
        public long terminal_id { get; set; }

        /// <summary>
        /// 名称
        /// </summary>
        [Required]
        [StringLength(256)]
        [SugarColumn(Length = 256)]
        public string name { get; set; }

        /// <summary>
        /// 存储路径
        /// </summary>
        [StringLength(1024)]
        [SugarColumn(Length = 1024, IsNullable = true)]
        public string path { get; set; }

        /// <summary>
        /// 远端节点
        /// </summary>
        public NasNodeEnums remote_node { get; set; }

        /// <summary>
        /// 远端路径
        /// </summary>
        [StringLength(1024)]
        [SugarColumn(Length = 1024, IsNullable = true)]
        public string remote_path { get; set; }

        /// <summary>
        /// 本地路径
        /// </summary>
        [StringLength(1024)]
        [SugarColumn(Length = 1024, IsNullable = true)]
        public string local_path { get; set; }

        /// <summary>
        /// 同步方向
        /// </summary>
        public NasSyncEnums sync { get; set; }

        /// <summary>
        /// 同步策略
        /// </summary>
        public ScmBoolEnum inc { get; set; }

        /// <summary>
        /// 冲突策略
        /// </summary>
        public NasCssEnum css { get; set; }

        /// <summary>
        /// 频次类型
        /// </summary>
        public ScmFeqTypeEnum feq_type { get; set; }

        /// <summary>
        /// 频次数值
        /// </summary>
        public int feq_qty { get; set; }

        /// <summary>
        /// 频次单位
        /// </summary>
        public ScmFeqUnitEnum feq_unit { get; set; }

        /// <summary>
        /// 保留天数
        /// </summary>
        public int days { get; set; }

        /// <summary>
        /// 包含所有
        /// </summary>
        [SugarColumn(Length = 1024, IsNullable = true)]
        public ScmBoolEnum include_all { get; set; }

        /// <summary>
        /// 包含分类
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<ScmFileKindEnum> include_cats { get; set; }

        /// <summary>
        /// 包含后缀
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<string> include_exts { get; set; }

        /// <summary>
        /// 包含文档
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<string> include_docs { get; set; }

        /// <summary>
        /// 包含目录
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<string> include_dirs { get; set; }

        /// <summary>
        /// 排除分类
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<ScmFileKindEnum> exclude_cats { get; set; }

        /// <summary>
        /// 排除后缀
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<string> exclude_exts { get; set; }

        /// <summary>
        /// 排除文档
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<string> exclude_docs { get; set; }

        /// <summary>
        /// 排除目录
        /// </summary>
        [SugarColumn(Length = 1024, IsJson = true, IsNullable = true)]
        public List<string> exclude_dirs { get; set; }

        /// <summary>
        /// 最小大小
        /// </summary>
        public int min_size { get; set; }

        /// <summary>
        /// 最小单位
        /// </summary>
        public int min_unit { get; set; }

        /// <summary>
        /// 最大大小
        /// </summary>
        public int max_size { get; set; }

        /// <summary>
        /// 最大单位
        /// </summary>
        public int max_unit { get; set; }

        /// <summary>
        /// 删除策略
        /// </summary>
        public NasDssEnum dss { get; set; } = NasDssEnum.Remove;

        /// <summary>
        /// 记录ID
        /// </summary>
        public long res_id { get; set; }

        public string GetStoragePath(string path)
        {
            return GetStoragePath(remote_node, path);
        }

        public static string GetStoragePath(NasNodeEnums node, string path)
        {
            if (path == null)
            {
                return null;
            }

            if (node == NasNodeEnums.Devices)
            {
                if (!path.StartsWith(NasEnv.PathDevices, StringComparison.OrdinalIgnoreCase))
                {
                    path = NasEnv.PathDevices + path;
                }
                return path;
            }

            if (node == NasNodeEnums.Public)
            {
                if (!path.StartsWith(NasEnv.PathPublic, StringComparison.OrdinalIgnoreCase))
                {
                    path = NasEnv.PathPublic + path;
                }
                return path;
            }

            if (node == NasNodeEnums.Secret)
            {
                if (!path.StartsWith(NasEnv.PathSecret, StringComparison.OrdinalIgnoreCase))
                {
                    path = NasEnv.PathSecret + path;
                }
                return path;
            }

            return path;
        }

        public string GetNativePath(string path)
        {
            return path;
        }
    }
}