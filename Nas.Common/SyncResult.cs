namespace Com.Scm.Nas.Sync.Dvo
{
    public class SyncResult
    {
        public bool success { get; set; }
        public int code { get; set; }
        public string message { get; set; }

        /// <summary>
        /// Nas对象ID
        /// </summary>
        public long id { get; set; }

        /// <summary>
        /// 资源版本
        /// </summary>
        public long ver { get; set; }

        public void SetSuccess()
        {
            success = true;
        }

        public void SetSuccess(long id)
        {
            this.id = id;
            success = true;
        }

        public void SetSuccess(long id, long ver)
        {
            this.id = id;
            this.ver = ver;
            success = true;
        }

        public void SetFailure(string message)
        {
            code = 0;
            this.message = message;
        }

        public void SetFailure(int code, string message)
        {
            this.code = code;
            this.message = message;
        }

        public static SyncResult Success()
        {
            return new SyncResult { success = true };
        }

        public static SyncResult Failure(string message)
        {
            return new SyncResult { success = false, message = message };
        }

        public static SyncResult Failure(int code, string message)
        {
            return new SyncResult { success = false, code = code, message = message };
        }

        /// <summary>
        /// 上传对象为空
        /// </summary>
        public const int RESULT_CODE_01 = 1;
        /// <summary>
        /// 终端授权异常
        /// </summary>
        public const int RESULT_CODE_02 = 2;
        /// <summary>
        /// 上传目录无效
        /// </summary>
        public const int RESULT_CODE_03 = 3;
        /// <summary>
        /// 不支持的操作
        /// </summary>
        public const int RESULT_CODE_04 = 4;

        /// <summary>
        /// 上传文档来源路径为空
        /// </summary>
        public const int RESULT_CODE_11 = 11;
        /// <summary>
        /// 上传文档不存在！
        /// </summary>
        public const int RESULT_CODE_12 = 12;
        /// <summary>
        /// 上传文档移动异常
        /// </summary>
        public const int RESULT_CODE_13 = 13;

        /// <summary>
        /// 上传文档摘要为空
        /// </summary>
        public const int RESULT_CODE_21 = 21;
        /// <summary>
        /// 摘要文档不存在
        /// </summary>
        public const int RESULT_CODE_22 = 22;
        /// <summary>
        /// 上传文档复制异常
        /// </summary>
        public const int RESULT_CODE_23 = 23;
    }
}
