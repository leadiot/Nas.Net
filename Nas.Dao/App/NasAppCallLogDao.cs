using Com.Scm.Dao.User;
using SqlSugar;

namespace Com.Scm.Nas.App
{
    [SugarTable("nas_app_calllog")]
    public class NasAppCallLogDao : ScmUserDataDao
    {
        public string number { get; set; }
        public string name { get; set; }
        public long date { get; set; }
        public int type { get; set; }
        public long duration { get; set; }
    }
}
