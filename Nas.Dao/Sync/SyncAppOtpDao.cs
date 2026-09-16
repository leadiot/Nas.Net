using Com.Scm.Dao.Sync;
using Com.Scm.Dao.User;
using Com.Scm.Enums;
using SqlSugar;

namespace Com.Scm.Nas.Sync
{
    [SugarTable("nas_app_otp")]
    public class SyncAppOtpDao : ScmUserDataDao, ISyncDao
    {
        /**
         * 发行方（如 Google、GitHub）
         */
        [SugarColumn(Length = 128, IsNullable = true)]
        public string issuer { get; set; }

        /**
         * 账号（如 user@example.com）
         */
        [SugarColumn(Length = 128)]
        public string account { get; set; }

        /**
         * 密钥（Base32 编码）
         */
        [SugarColumn(Length = 128)]
        public string secret { get; set; }

        /**
         * 密钥加密算法
         */
        public int secret_alg { get; set; }
        public const int SECRET_ALG_PLAIN = 1;

        /**
         * 算法：1=SHA1, 2=SHA256, 3=SHA512
         */
        public int algorithm = ALGORITHM_SHA1;
        public const int ALGORITHM_SHA1 = 1;
        public const int ALGORITHM_SHA256 = 2;
        public const int ALGORITHM_SHA512 = 3;

        /**
         * 位数：6 或 8
         */
        public int digits { get; set; } = 6;

        /**
         * 周期（秒）
         */
        public int period { get; set; } = 30;

        /// <summary>
        /// 终端 ID
        /// </summary>
        public long terminal_id { get; set; }

        /// <summary>
        /// 修改时间
        /// </summary>
        public long modify_time { get; set; }

        /// <summary>
        /// 删除标记
        /// </summary>
        public ScmRowDeleteEnum row_delete { get; set; }

        /// <summary>
        /// 同步时间
        /// </summary>
        public long sync_time { get; set; }
    }
}
