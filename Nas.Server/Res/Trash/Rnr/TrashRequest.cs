namespace Com.Scm.Nas.Res.Trash.Rnr
{
    /// <summary>
    /// 回收站操作请求
    /// </summary>
    public class TrashRequest
    {
        /// <summary>
        /// 记录ID，为空时表示全部
        /// </summary>
        public List<long> ids { get; set; } = new List<long>();
    }
}
