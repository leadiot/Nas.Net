namespace Com.Scm.Nas.Res.Secret
{
    /// <summary>
    /// 私密空间口令
    /// </summary>
    public class NasSecretPassDto
    {
        /// <summary>
        /// 新口令
        /// </summary>
        public string passcode { get; set; }

        /// <summary>
        /// 原口令（修改口令时必填）
        /// </summary>
        public string old_passcode { get; set; }
    }
}
