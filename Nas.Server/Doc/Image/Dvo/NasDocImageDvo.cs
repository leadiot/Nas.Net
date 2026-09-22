using Com.Scm.Dvo;
using Com.Scm.Enums;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Doc.Image.Dvo
{
    public class NasDocImageDvo : ScmDataDvo
    {
        /// <summary>
        /// 文件资源ID（关联 nas_res_file 表）
        /// </summary>
        public long res_id { get; set; }

        /// <summary>
        /// 资源所在目录ID（关联 nas_res_file.dir_id，供客户端打开图片浏览时定位目录）
        /// </summary>
        public long dir_id { get; set; }

        /// <summary>
        /// 文件路径
        /// </summary>
        [Required]
        [StringLength(1024)]
        public string path { get; set; }

        /// <summary>
        /// 文件名称
        /// </summary>
        [StringLength(256)]
        public string name { get; set; }

        /// <summary>
        /// 文件大小（字节）
        /// </summary>
        public long size { get; set; }

        /// <summary>
        /// 图片宽度
        /// </summary>
        public int width { get; set; }

        /// <summary>
        /// 图片高度
        /// </summary>
        public int height { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public float lng { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public float lat { get; set; }

        /// <summary>
        /// 国家
        /// </summary>
        [StringLength(128)]
        public string country { get; set; }

        /// <summary>
        /// 省市
        /// </summary>
        [StringLength(128)]
        public string province { get; set; }

        /// <summary>
        /// 城市
        /// </summary>
        [StringLength(128)]
        public string city { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        [StringLength(256)]
        public string address { get; set; }

        /// <summary>
        /// 位置
        /// </summary>
        [StringLength(256)]
        public string location { get; set; }

        /// <summary>
        /// 人脸数量
        /// </summary>
        public int face_count { get; set; }

        /// <summary>
        /// 颜色数量
        /// </summary>
        public int color_count { get; set; }

        /// <summary>
        /// 拍摄时间
        /// </summary>
        public long shoot_time { get; set; }

        /// <summary>
        /// 分类ID（关联 nas_doc_image_cat 表）
        /// </summary>
        public long cat_id { get; set; }

        /// <summary>
        /// EXIF信息（JSON存储）
        /// </summary>
        public string exif_json { get; set; }

        /// <summary>
        /// 分析状态
        /// </summary>
        public ScmHandleEnum handle { get; set; } = ScmHandleEnum.Todo;

        /// <summary>
        /// 分析结果
        /// </summary>
        public ScmResultEnum result { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        [StringLength(1024)]
        public string error_message { get; set; }
    }
}
