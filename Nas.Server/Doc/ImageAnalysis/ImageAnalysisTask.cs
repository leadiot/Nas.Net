using Com.Scm.Utils;

namespace Com.Scm.Nas.Doc.ImageAnalysis
{
    /// <summary>
    /// 图片分析任务
    /// </summary>
    public class ImageAnalysisTask
    {
        /// <summary>
        /// 图片文件的物理路径
        /// </summary>
        public string ImagePath { get; set; }

        /// <summary>
        /// 资源ID
        /// </summary>
        public long ResId { get; set; }

        /// <summary>
        /// 操作类型
        /// </summary>
        public NasOptEnums Opt { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public long CreateTime { get; set; } = TimeUtils.GetUnixTime();
    }
}
