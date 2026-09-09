using Com.Scm.Dto;
using Com.Scm.Enums;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Cfg
{
    /// <summary>
    /// 驱动
    /// </summary>
    public class NasCfgFolderDto : ScmDataDto
    {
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
        public string name { get; set; }

        /// <summary>
        /// 服务路径
        /// </summary>
        [StringLength(1024)]
        public string path { get; set; }

        /// <summary>
        /// 本地路径
        /// </summary>
        [StringLength(1024)]
        public string local_path { get; set; }

        /// <summary>
        /// 远端节点
        /// </summary>
        public NasNodeEnums remote_node { get; set; }

        /// <summary>
        /// 远端路径
        /// </summary>
        [StringLength(1024)]
        public string remote_path { get; set; }

        /// <summary>
        /// 删除策略
        /// </summary>
        public NasDssEnum dss { get; set; }

        /// <summary>
        /// 记录ID
        /// </summary>
        public long res_id { get; set; }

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
        public ScmFeqUnitEnum feqUnit { get; set; }

        /// <summary>
        /// 保留天数
        /// </summary>
        public int days { get; set; }

        /// <summary>
        /// 包含所有
        /// </summary>
        public ScmBoolEnum include_all { get; set; }

        /// <summary>
        /// 包含分类
        /// </summary>
        public List<ScmFileKindEnum> include_cats { get; set; }

        /// <summary>
        /// 包含后缀
        /// </summary>
        public List<string> include_exts { get; set; }

        /// <summary>
        /// 包含文档
        /// </summary>
        public List<string> include_docs { get; set; }

        /// <summary>
        /// 包含目录
        /// </summary>
        public List<string> include_dirs { get; set; }

        /// <summary>
        /// 排除分类
        /// </summary>
        public List<ScmFileKindEnum> exclude_cats { get; set; }

        /// <summary>
        /// 排除后缀
        /// </summary>
        public List<string> exclude_exts { get; set; }

        /// <summary>
        /// 排除文档
        /// </summary>
        public List<string> exclude_docs { get; set; }

        /// <summary>
        /// 排除目录
        /// </summary>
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
    }
}