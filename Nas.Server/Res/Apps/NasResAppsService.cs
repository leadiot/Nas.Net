using Com.Scm.Dsa;
using Com.Scm.Mqtt;
using Com.Scm.Service;
using Com.Scm.Token;
using Microsoft.AspNetCore.Mvc;

namespace Com.Scm.Nas.Res.Apps
{
    /// <summary>
    /// 应用服务
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasResAppsService : ApiService
    {
        protected readonly SugarRepository<NasResFileDao> _thisRepository;
        protected readonly IJwtTokenHolder _jwtHolder;
        protected readonly IMqttPublisher _Publisher;

        public NasResAppsService(SugarRepository<NasResFileDao> thisRepository,
            IJwtTokenHolder jwtHolder,
            IMqttPublisher publisher)
        {
            _thisRepository = thisRepository;
            _jwtHolder = jwtHolder;
            _Publisher = publisher;
        }

        protected long GetRootDirId()
        {
            var path = NasEnv.PathApps;
            var dao = _thisRepository.AsQueryable()
                .Where(a => a.path == path)
                .First();

            return dao != null ? dao.id : 0;
        }
    }
}
