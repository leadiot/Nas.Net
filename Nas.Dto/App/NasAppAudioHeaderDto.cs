using Com.Scm.Dto;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.App
{
    public class NasAppAudioHeaderDto : ScmDataDto
    {
        /// <summary>
        /// 名称
        /// </summary>
        [Required]
        [StringLength(128)]
        public string title { get; set; }

        /// <summary>
        /// 数量
        /// </summary>
        public int qty { get; set; }

        /// <summary>
        /// 封面
        /// </summary>
        [StringLength(64)]
        public string cover { get; set; }
    }
}
