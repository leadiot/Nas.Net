using Com.Scm.Dao;
using Com.Scm.Dao.User;
using Com.Scm.Enums;
using SqlSugar;

namespace Com.Scm.Nas.Sync
{
    [SugarTable("nas_app_otp_terminal")]
    public class NasAppOtpTerminalDao : ScmUserDataDao, IDeleteDao, IUpdateDao
    {
        public long sys_id { get; set; }

        public long terminal_id { get; set; }

        public long modify_time { get; set; }

        public ScmRowDeleteEnum row_delete { get; set; }
    }
}
