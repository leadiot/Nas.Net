using Com.Scm.Dsa;
using Com.Scm.Mqtt;
using Com.Scm.Nas.Res.File;
using Com.Scm.Token;
using SqlSugar;

namespace Com.Scm.Nas.Res.Apps
{
    public class NasResAppsService : NasResFileService
    {
        public NasResAppsService(SugarRepository<NasResFileDao> thisRepository,
            ISqlSugarClient sqlClient,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher)
            : base(thisRepository, sqlClient, jwtHolder, resHolder, publisher)
        {
        }

        protected override long GetRootDirId()
        {
            var path = NasEnv.PathApps;
            var dao = _thisRepository.AsQueryable()
                .Where(a => a.path == path)
                .First();

            return dao != null ? dao.id : 0;
        }
    }
}
