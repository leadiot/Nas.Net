using Com.Scm.Enums;

namespace Com.Scm.Nas.Sync.Folder.Rnr
{
    public class ListFileRequest : ScmSearchPageRequest
    {
        public long dir_id { get; set; }

        public bool by_path { get; set; }

        public string path { get; set; }

        public ScmFileKindEnum kind { get; set; }
    }
}
