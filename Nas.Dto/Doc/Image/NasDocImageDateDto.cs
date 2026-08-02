using Com.Scm.Dto;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Doc.Image
{
    public class NasDocImageDateDto : ScmDto
    {
        /// <summary>
        /// 拍摄日期，格式为yyyy-MM-dd
        /// </summary>
        [StringLength(10)]
        public string date { get; set; }

        /// <summary>
        /// 引用数量
        /// </summary>
        public int qty { get; set; }
    }
}
