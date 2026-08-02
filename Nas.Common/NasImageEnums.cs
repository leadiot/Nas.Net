namespace Com.Scm.Nas
{
    public enum NasImageRatioEnum
    {
        None = 0,
        /// <summary>
        /// 方图
        /// </summary>
        Squared = 1,
        /// <summary>
        /// 横图
        /// </summary>
        NormalWidth = 2,
        /// <summary>
        /// 竖图
        /// </summary>
        NormalHeight = 3,
        /// <summary>
        /// 超宽图
        /// </summary>
        OverWidth = 4,
        /// <summary>
        /// 超长图
        /// </summary>
        OverHeight = 5,
        /// <summary>
        /// 其它
        /// </summary>
        Other = 6,
    }

    public enum NasImageSizeEnum
    {
        None = 0,
        /// <summary>
        /// 小图
        /// </summary>
        Small = 1,
        /// <summary>
        /// 中图
        /// </summary>
        Medium = 2,
        /// <summary>
        /// 大图
        /// </summary>
        Large = 3,
    }

    public enum NasImageDateEnum
    {
        None = 0,
        /// <summary>
        /// 拍摄日期
        /// </summary>
        ShootDate = 1,
        /// <summary>
        /// 上传日期
        /// </summary>
        CreateDate = 2,
        /// <summary>
        /// 修改日期
        /// </summary>
        ChangeDate = 3,
    }
}
