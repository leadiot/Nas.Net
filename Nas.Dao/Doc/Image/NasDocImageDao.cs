using Com.Scm.Dao;
using Com.Scm.Enums;
using SqlSugar;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Image
{
    /// <summary>
    /// 图片分析记录
    /// </summary>
    [SugarTable("nas_doc_image")]
    public class NasDocImageDao : ScmDataDao
    {
        /// <summary>
        /// 文件资源ID（关联 nas_res_file 表）
        /// </summary>
        public long res_id { get; set; }

        /// <summary>
        /// 文件路径
        /// </summary>
        [Required]
        [StringLength(1024)]
        [SugarColumn(Length = 1024)]
        public string path { get; set; }

        /// <summary>
        /// 文件名称
        /// </summary>
        [StringLength(256)]
        [SugarColumn(Length = 256)]
        public string name { get; set; }

        /// <summary>
        /// 文件大小（字节）
        /// </summary>
        public long size { get; set; }

        /// <summary>
        /// 文件格式（jpg、png、gif等）
        /// </summary>
        [SugarColumn(Length = 16)]
        public string format { get; set; }

        /// <summary>
        /// 图片宽度
        /// </summary>
        public int width { get; set; }

        /// <summary>
        /// 图片高度
        /// </summary>
        public int height { get; set; }

        /// <summary>
        /// 缩放比例X
        /// </summary>
        [StringLength(16)]
        [SugarColumn(Length = 16)]
        public string ratio { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public double lng { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public double lat { get; set; }

        /// <summary>
        /// 国家
        /// </summary>
        [StringLength(128)]
        [SugarColumn(Length = 128, IsNullable = true)]
        public string country { get; set; }

        /// <summary>
        /// 省市
        /// </summary>
        [StringLength(128)]
        [SugarColumn(Length = 128, IsNullable = true)]
        public string province { get; set; }

        /// <summary>
        /// 城市
        /// </summary>
        [StringLength(128)]
        [SugarColumn(Length = 128, IsNullable = true)]
        public string city { get; set; }

        /// <summary>
        /// 地址
        /// </summary>
        [StringLength(256)]
        [SugarColumn(Length = 256, IsNullable = true)]
        public string address { get; set; }

        /// <summary>
        /// 位置
        /// </summary>
        [StringLength(256)]
        [SugarColumn(Length = 256, IsNullable = true)]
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
        /// 拍摄日期
        /// </summary>
        public long shoot_date { get; set; }

        /// <summary>
        /// 分类ID（关联 nas_doc_image_cat 表）
        /// </summary>
        public long cat_id { get; set; }

        /// <summary>
        /// 修改日期
        /// </summary>
        public long change_date { get; set; }

        /// <summary>
        /// 创建日期
        /// </summary>
        public long create_date { get; set; }

        /// <summary>
        /// EXIF信息（JSON存储）
        /// </summary>
        [SugarColumn(ColumnDataType = "text", IsNullable = true)]
        public string exif_json { get; set; }

        /// <summary>
        /// 分析状态
        /// </summary>
        [SugarColumn(IsNullable = false)]
        public ScmHandleEnum handle { get; set; } = ScmHandleEnum.Todo;

        /// <summary>
        /// 分析结果
        /// </summary>
        public ScmResultEnum result { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        [StringLength(1024)]
        [SugarColumn(Length = 1024, IsNullable = true)]
        public string error_message { get; set; }

        public override void PrepareCreate(long userId)
        {
            base.PrepareCreate(userId);

            CheckNull();
        }

        public override void PrepareUpdate(long userId)
        {
            base.PrepareUpdate(userId);

            CheckNull();
        }

        private void CheckNull()
        {
            if (string.IsNullOrEmpty(this.format))
            {
                this.format = "";
            }
            if (string.IsNullOrEmpty(this.ratio))
            {
                this.ratio = "";
            }
        }
    }
}
