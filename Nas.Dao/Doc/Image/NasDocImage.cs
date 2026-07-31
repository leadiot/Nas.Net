using Com.Scm.Dao;
using SqlSugar;

namespace Com.Scm.Nas.Doc.Image
{
    [SugarTable("nas_doc_image")]
    public class NasDocImage : ScmDataDao
    {
        /// <summary>
        /// 文件ID
        /// </summary>
        public long res_id { get; set; }

        /// <summary>
        /// 图像宽度
        /// </summary>
        public int width { get; set; }

        /// <summary>
        /// 图像高度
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
        public string country { get; set; }

        /// <summary>
        /// 省市
        /// </summary>
        public string province { get; set; }

        /// <summary>
        /// 城市
        /// </summary>
        public string city { get; set; }

        /// <summary>
        /// 景点
        /// </summary>
        public string address { get; set; }

        /// <summary>
        /// 颜色数量
        /// </summary>
        public int color_count { get; set; }

        /// <summary>
        /// 人脸数量
        /// </summary>
        public int face_count { get; set; }

        /// <summary>
        /// EXIF数量
        /// </summary>
        public int exif_count { get; set; }
    }
}
