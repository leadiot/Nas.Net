using Com.Scm.Dao;
using Com.Scm.Utils;

namespace Com.Scm.Nas
{
    public class NasSyncDataDao : ScmDataDao
    {
        public long last_sync_time { get; set; }

        public long modify_time { get; set; }

        public override void PrepareCreate(long userId)
        {
            base.PrepareCreate(userId);

            modify_time = TimeUtils.GetUnixTime();
            last_sync_time = modify_time;
        }
    }
}
