using Com.Scm.Dto;
using Com.Scm.Enums;
using System.ComponentModel.DataAnnotations;

namespace Com.Scm.Nas.Sync
{
    public class SyncAppOtpDto : ScmDataDto, INasSyncDataDto
    {
        /**
         * 发行方（如 Google、GitHub）
         */
        [StringLength(128)]
        public string issuer { get; set; }

        /**
         * 账号（如 user@example.com）
         */
        [Required]
        [StringLength(128)]
        public string account { get; set; }

        /**
         * 密钥（Base32 编码）
         */
        [Required]
        [StringLength(128)]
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

        public long nas_id { get; set; }

        public long modify_time { get; set; }

        public ScmRowDeleteEnum row_delete { get; set; }

        /// <summary>
        /// 上次同步时间
        /// </summary>
        public long last_sync_time { get; set; }

        /// <summary>
        /// 同步结果
        /// </summary>
        public NasSyncResultEnum sync_result { get; set; }
    }
}
