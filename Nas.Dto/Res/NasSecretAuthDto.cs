namespace Com.Scm.Nas.Res.Secret
{
    /// <summary>
    /// 私密空间授权信息
    /// </summary>
    public class NasSecretAuthDto
    {
        /// <summary>
        /// 短期令牌
        /// </summary>
        public string token { get; set; }

        /// <summary>
        /// 有效期（秒）
        /// </summary>
        public long expire_in { get; set; }
    }
}
