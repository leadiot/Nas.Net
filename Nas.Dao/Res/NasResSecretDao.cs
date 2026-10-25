using Com.Scm.Dao.User;
using SqlSugar;

namespace Com.Scm.Nas.Res
{
    /// <summary>
    /// 私密空间口令
    /// </summary>
    [SugarTable("nas_res_secret")]
    public class NasResSecretDao : ScmUserDataDao
    {
        /// <summary>
        /// 口令摘要（PBKDF2）
        /// </summary>
        [SugarColumn(Length = 256)]
        public string pass_hash { get; set; }

        /// <summary>
        /// 摘要盐值（Base64）
        /// </summary>
        [SugarColumn(Length = 64)]
        public string pass_salt { get; set; }

        /// <summary>
        /// 摘要迭代次数
        /// </summary>
        public int pass_iter { get; set; }
    }
}
