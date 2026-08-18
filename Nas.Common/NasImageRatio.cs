namespace Com.Scm.Nas
{
    /// <summary>
    /// 宽高比
    /// </summary>
    public struct NasImageRatio
    {
        /// <summary>
        /// 宽
        /// </summary>
        public int W { get; set; }

        /// <summary>
        /// 高
        /// </summary>
        public int H { get; set; }

        public NasImageRatio(int w, int h)
        {
            W = w;
            H = h;
        }

        /// <summary>
        /// 是否为横向（宽 > 高）
        /// </summary>
        public bool IsLandscape => W > H;

        /// <summary>
        /// 是否为纵向（高 > 宽）
        /// </summary>
        public bool IsPortrait => H > W;

        /// <summary>
        /// 是否为正方形
        /// </summary>
        public bool IsSquare => W == H && W > 0;

        /// <summary>
        /// 比值（宽/高）
        /// </summary>
        public double Value => H == 0 ? 0 : (double)W / H;

        public override string ToString() => $"{W}:{H}";
    }
}
