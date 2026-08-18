namespace Com.Scm.Nas.Sync.Folder.Rnr
{
    public class GetDirRequest : ScmSearchPageRequest
    {
        public long dir_id { get; set; }

        public bool by_path { get; set; }

        public string path { get; set; }
    }
}
