using Com.Scm.Dsa;
using Com.Scm.Dto;
using Com.Scm.Enums;
using Com.Scm.Exceptions;
using Com.Scm.Mqtt;
using Com.Scm.Nas.Res.File.Dvo;
using Com.Scm.Service;
using Com.Scm.Token;
using Com.Scm.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using System.Collections.Concurrent;
using System.Security.Cryptography;

namespace Com.Scm.Nas.Res.Secret
{
    /// <summary>
    /// 私密空间服务接口
    /// </summary>
    [ApiExplorerSettings(GroupName = "nas")]
    public class NasResSecretService : ApiService
    {
        protected readonly SugarRepository<NasResFileDao> _thisRepository;
        protected readonly IJwtTokenHolder _jwtHolder;
        protected readonly IMqttPublisher _Publisher;
        private readonly IHttpContextAccessor _HttpContextAccessor;

        /// <summary>
        /// 私密令牌请求头
        /// </summary>
        public const string HEADER_SECRET_TOKEN = "X-Secret-Token";
        /// <summary>
        /// 令牌有效期（秒）
        /// </summary>
        private const long TOKEN_EXPIRE_SECONDS = 600;
        /// <summary>
        /// 连续错误次数上限
        /// </summary>
        private const int MAX_FAIL_COUNT = 5;
        /// <summary>
        /// 达到上限后的锁定时间（秒）
        /// </summary>
        private const long LOCK_SECONDS = 60;
        /// <summary>
        /// PBKDF2 迭代次数
        /// </summary>
        private const int PASS_ITERATIONS = 100000;
        private const int SALT_SIZE = 16;
        private const int PASS_SIZE = 32;

        /// <summary>
        /// 短期令牌（令牌 → 用户与过期时间）
        /// </summary>
        private static readonly ConcurrentDictionary<string, SecretTokenInfo> _tokens = new();
        /// <summary>
        /// 口令错误信息（用户 → 失败计数与锁定时点）
        /// </summary>
        private static readonly ConcurrentDictionary<long, SecretFailInfo> _fails = new();

        public NasResSecretService(SugarRepository<NasResFileDao> thisRepository,
            ISqlSugarClient sqlClient,
            IJwtTokenHolder jwtHolder,
            IResHolder resHolder,
            IMqttPublisher publisher,
            IHttpContextAccessor httpContextAccessor)
        {
            _thisRepository = thisRepository;
            _SqlClient = sqlClient;
            _jwtHolder = jwtHolder;
            _ResHolder = resHolder;
            _Publisher = publisher;
            _HttpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// 查询分页
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        public async Task<ScmPageResultDto<NasResFileDvo>> GetPagesAsync(SearchRequest request)
        {
            var token = _jwtHolder.GetToken();
            var secretToken = _HttpContextAccessor.HttpContext?.Request.Headers[NasResSecretService.HEADER_SECRET_TOKEN].ToString();
            if (!IsTokenValid(token.user_id, secretToken))
            {
                // 客户端按消息中的 401 识别令牌失效，并重新锁定私密目录
                throw new BusinessException("401 私密空间未解锁，请重新输入口令！");
            }

            if (!IsNormalId(request.dir_id))
            {
                request.dir_id = 0;
            }

            var result = await _thisRepository.AsQueryable()
                .Where(a => a.is_delete == ScmBoolEnum.False)
                .WhereIF(request.opt == File.Dvo.SearchOption.ByDir, a => a.dir_id == request.dir_id)
                .WhereIF(request.opt == File.Dvo.SearchOption.ByKind, a => a.kind == request.kind)
                .WhereIF(request.opt == File.Dvo.SearchOption.ByPath, a => a.path == request.path)
                .WhereIF(!request.IsAllStatus(), a => a.row_status == request.row_status)
                //.WhereIF(IsValidId(request.option_id), a => a.option_id == request.option_id)
                .WhereIF(!string.IsNullOrEmpty(request.key), a => a.name.Contains(request.key))
                .OrderBy(a => a.type, OrderByType.Asc)
                .OrderBy(a => a.name, OrderByType.Asc)
                .Select<NasResFileDvo>()
                .ToPageAsyncV2(request.page, request.limit);

            Prepare(result.Items);
            return result;
        }

        /// <summary>
        /// 查询口令状态
        /// </summary>
        /// <returns></returns>
        public async Task<NasSecretStatusDto> GetStatusAsync()
        {
            var userId = GetUserId();

            var dao = await _SqlClient.Queryable<NasResSecretDao>()
                .Where(a => a.user_id == userId)
                .FirstAsync();

            return new NasSecretStatusDto
            {
                has_passcode = dao != null && !string.IsNullOrEmpty(dao.pass_hash)
            };
        }

        /// <summary>
        /// 校验口令
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<NasSecretAuthDto> PostVerifyAsync(NasSecretPassDto model)
        {
            var userId = GetUserId();
            CheckLock(userId);

            var passcode = model?.passcode;
            if (string.IsNullOrEmpty(passcode))
            {
                throw new BusinessException("请输入口令！");
            }

            var dao = await _SqlClient.Queryable<NasResSecretDao>()
                .Where(a => a.user_id == userId)
                .FirstAsync();
            if (dao == null || string.IsNullOrEmpty(dao.pass_hash))
            {
                throw new BusinessException("尚未设置口令！");
            }

            if (!VerifyPasscode(passcode, dao))
            {
                RecordFail(userId);
            }

            ClearFail(userId);

            return IssueToken(userId);
        }

        /// <summary>
        /// 设置或修改口令
        /// </summary>
        /// <param name="model"></param>
        /// <returns></returns>
        public async Task<NasSecretAuthDto> PostSetAsync(NasSecretPassDto model)
        {
            var userId = GetUserId();

            var passcode = model?.passcode?.Trim();
            if (string.IsNullOrEmpty(passcode))
            {
                throw new BusinessException("请输入新口令！");
            }
            if (passcode.Length < 4 || passcode.Length > 32)
            {
                throw new BusinessException("口令长度为 4-32 位！");
            }

            var dao = await _SqlClient.Queryable<NasResSecretDao>()
                .Where(a => a.user_id == userId)
                .FirstAsync();

            if (dao != null && !string.IsNullOrEmpty(dao.pass_hash))
            {
                // 修改口令需校验原口令
                CheckLock(userId);

                var oldPasscode = model?.old_passcode;
                if (string.IsNullOrEmpty(oldPasscode))
                {
                    throw new BusinessException("请输入原口令！");
                }
                if (!VerifyPasscode(oldPasscode, dao))
                {
                    RecordFail(userId);
                }

                ClearFail(userId);
            }

            var salt = RandomNumberGenerator.GetBytes(SALT_SIZE);
            var passHash = Convert.ToBase64String(HashPasscode(passcode, salt, PASS_ITERATIONS));
            var passSalt = Convert.ToBase64String(salt);

            if (dao == null)
            {
                dao = new NasResSecretDao();
                dao.pass_hash = passHash;
                dao.pass_salt = passSalt;
                dao.pass_iter = PASS_ITERATIONS;
                dao.PrepareCreate(userId);

                await _SqlClient.Insertable(dao).ExecuteCommandAsync();
            }
            else
            {
                dao.pass_hash = passHash;
                dao.pass_salt = passSalt;
                dao.pass_iter = PASS_ITERATIONS;
                dao.PrepareUpdate(userId);

                await _SqlClient.Updateable(dao).ExecuteCommandAsync();
            }

            // 口令变更后，之前签发的令牌全部失效
            RemoveTokens(userId);

            return IssueToken(userId);
        }

        #region 令牌处理
        /// <summary>
        /// 是否为私密目录（含子目录）
        /// </summary>
        /// <param name="path"></param>
        /// <returns></returns>
        public static bool IsSecretPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            return path.Equals(NasEnv.PathSecret, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(NasEnv.PathSecret + "/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 校验私密令牌是否有效
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="token"></param>
        /// <returns></returns>
        public static bool IsTokenValid(long userId, string token)
        {
            if (userId <= 0 || string.IsNullOrEmpty(token))
            {
                return false;
            }

            if (!_tokens.TryGetValue(token, out var info))
            {
                return false;
            }

            if (info.user_id != userId || info.expire_time <= TimeUtils.GetUnixTime())
            {
                _tokens.TryRemove(token, out _);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 签发短期令牌
        /// </summary>
        /// <param name="userId"></param>
        /// <returns></returns>
        private static NasSecretAuthDto IssueToken(long userId)
        {
            CleanExpiredTokens();

            var token = Guid.NewGuid().ToString("N");
            var expire = TimeUtils.GetUnixTime() + TOKEN_EXPIRE_SECONDS * 1000;

            _tokens[token] = new SecretTokenInfo
            {
                user_id = userId,
                expire_time = expire
            };

            return new NasSecretAuthDto
            {
                token = token,
                expire_in = TOKEN_EXPIRE_SECONDS
            };
        }

        /// <summary>
        /// 清理已过期令牌
        /// </summary>
        private static void CleanExpiredTokens()
        {
            var now = TimeUtils.GetUnixTime();
            foreach (var item in _tokens)
            {
                if (item.Value.expire_time <= now)
                {
                    _tokens.TryRemove(item.Key, out _);
                }
            }
        }

        /// <summary>
        /// 移除指定用户的所有令牌
        /// </summary>
        /// <param name="userId"></param>
        private static void RemoveTokens(long userId)
        {
            foreach (var item in _tokens)
            {
                if (item.Value.user_id == userId)
                {
                    _tokens.TryRemove(item.Key, out _);
                }
            }
        }
        #endregion

        #region 口令处理
        /// <summary>
        /// 计算口令摘要
        /// </summary>
        private static byte[] HashPasscode(string passcode, byte[] salt, int iterations)
        {
            return Rfc2898DeriveBytes.Pbkdf2(passcode, salt, iterations, HashAlgorithmName.SHA256, PASS_SIZE);
        }

        /// <summary>
        /// 校验口令
        /// </summary>
        private static bool VerifyPasscode(string passcode, NasResSecretDao dao)
        {
            try
            {
                var salt = Convert.FromBase64String(dao.pass_salt);
                var expected = Convert.FromBase64String(dao.pass_hash);
                var iterations = dao.pass_iter > 0 ? dao.pass_iter : PASS_ITERATIONS;

                var actual = HashPasscode(passcode, salt, iterations);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>
        /// 检查是否处于锁定期
        /// </summary>
        private static void CheckLock(long userId)
        {
            if (!_fails.TryGetValue(userId, out var fail))
            {
                return;
            }

            lock (fail)
            {
                var wait = fail.lock_until - TimeUtils.GetUnixTime();
                if (wait > 0)
                {
                    throw new BusinessException($"错误次数过多，请 {(wait + 999) / 1000} 秒后再试！");
                }
            }
        }

        /// <summary>
        /// 记录一次错误，按 1/2/4/8 秒退避，连续 5 次后锁定 60 秒
        /// </summary>
        private static void RecordFail(long userId)
        {
            var fail = _fails.GetOrAdd(userId, _ => new SecretFailInfo());

            lock (fail)
            {
                fail.count++;

                if (fail.count >= MAX_FAIL_COUNT)
                {
                    fail.count = 0;
                    fail.lock_until = TimeUtils.GetUnixTime() + LOCK_SECONDS * 1000;

                    throw new BusinessException($"错误次数过多，请 {LOCK_SECONDS} 秒后再试！");
                }

                var seconds = 1L << (fail.count - 1);
                fail.lock_until = TimeUtils.GetUnixTime() + seconds * 1000;

                throw new BusinessException($"口令不正确，请 {seconds} 秒后再试！");
            }
        }

        /// <summary>
        /// 清除错误计数
        /// </summary>
        private static void ClearFail(long userId)
        {
            _fails.TryRemove(userId, out _);
        }
        #endregion

        /// <summary>
        /// 当前用户
        /// </summary>
        private long GetUserId()
        {
            var token = _jwtHolder.GetToken();
            if (token == null || token.user_id <= 0)
            {
                throw new BusinessException("用户未登录！");
            }

            return token.user_id;
        }

        private class SecretTokenInfo
        {
            public long user_id { get; set; }

            public long expire_time { get; set; }
        }

        private class SecretFailInfo
        {
            public int count;

            public long lock_until;
        }
    }
}
