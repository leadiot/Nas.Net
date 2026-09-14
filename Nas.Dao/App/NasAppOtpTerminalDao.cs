using Com.Scm.Dao.Sync;
using Com.Scm.Dao.Terminal;
using SqlSugar;

namespace Com.Scm.Nas.App
{
    [SugarTable("nas_app_otp_terminal")]
    public class NasAppOtpTerminalDao : ScmTerminalDataDao, ISyncDao
    {
        public long sys_id { get; set; }

        public long sync_time { get; set; }
    }
}
