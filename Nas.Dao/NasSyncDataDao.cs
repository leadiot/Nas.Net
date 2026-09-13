using Com.Scm.Dao;
using Com.Scm.Dao.User;
using Com.Scm.Enums;

namespace Com.Scm.Nas
{
    [ScmTable(isIgnore: true)]
    public class NasSyncDataDao : ScmUserDataDao, INasSyncDao, IDeleteDao
    {
        public long terminal_id { get; set; }

        public long modify_time { get; set; }

        public ScmRowDeleteEnum row_delete { get; set; }
    }
}
