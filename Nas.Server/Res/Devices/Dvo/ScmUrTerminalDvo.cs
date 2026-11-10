using Com.Scm.Dvo;
using Com.Scm.Enums;

namespace Com.Scm.Nas.Res.Device.Dvo
{
    public class ScmUrTerminalDvo : ScmDataDvo
    {
        public ScmClientTypeEnum types { get; set; }

        public string codes { get; set; }

        public string codec { get; set; }

        public string names { get; set; }

        public string namec { get; set; }

        public string icon { get; set; }

        public ScmBoolEnum online { get; set; }

        public string remark { get; set; }

        public ScmUsagesEnum usages { get; set; }
    }
}
