using Com.Scm.Dto;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.App
{
    public class NasAppPhotoHeaderDto : ScmDataDto
    {
        /// <summary>
        /// 名称
        /// </summary>
        [Required]
        [StringLength(128)]
        public string namec { get; set; }

        /// <summary>
        /// 显示排序
        /// </summary>
        public int od { get; set; }

        /// <summary>
        /// 数量
        /// </summary>
        public int qty { get; set; }

        /// <summary>
        /// 封面
        /// </summary>
        [StringLength(64)]
        public string cover { get; set; }

        /// <summary>
        /// 相册封面生成方式
        /// </summary>
        public NasCoverGenEnum gen { get; set; }
    }
}
