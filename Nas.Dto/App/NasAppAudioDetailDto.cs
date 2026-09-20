using Com.Scm.Dto;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.App
{
    public class NasAppAudioDetailDto : ScmDataDto
    {
        /// <summary>
        /// 收藏ID
        /// </summary>
        public long header_id { get; set; }

        /// <summary>
        /// 资源ID
        /// </summary>
        public long res_id { get; set; }

        /// <summary>
        /// 资源名称
        /// </summary>
        [Required]
        [StringLength(256)]
        public string namec { get; set; }
    }
}
