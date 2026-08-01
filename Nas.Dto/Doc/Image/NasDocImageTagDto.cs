using Com.Scm.Dto;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Doc.Image
{
    public class NasDocImageTagDto : ScmDataDto
    {
        public long image_id { get; set; }

        [Required]
        [StringLength(32)]
        public string namec { get; set; }

        public int qty { get; set; }
    }
}
