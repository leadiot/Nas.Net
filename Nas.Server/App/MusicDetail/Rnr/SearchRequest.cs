namespace Com.Scm.Nas.App.AudioDetail.Rnr
{
    public class SearchRequest : ScmSearchPageRequest
    {
        /// <summary>
        /// 收藏（播放列表）ID
        /// </summary>
        public long header_id { get; set; }
    }
}
