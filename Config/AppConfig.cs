// 配置模型与加载（对应 Go 版 config 包 / Java 版 application.yml）。
// 优先级（后者覆盖前者）：本文件默认值 -> 项目根目录 .env（DotNetEnv 解析）-> 操作系统环境变量。
namespace RuoYi.Config;

public sealed class RuoyiOptions
{
    public string Name { get; set; } = "RuoYi";
    public string Version { get; set; } = "3.9.2";
    public string CopyrightYear { get; set; } = "2026";
    public string Profile { get; set; } = "D:/ruoyi/uploadPath";
    public bool AddressEnabled { get; set; }
    public string CaptchaType { get; set; } = "math";
}

public sealed class ServerOptions
{
    public int Port { get; set; } = 8080;
}

public sealed class UserOptions
{
    public PasswordOptions Password { get; set; } = new();
}

public sealed class PasswordOptions
{
    public int MaxRetryCount { get; set; } = 5;
    public int LockTime { get; set; } = 10;
}

public sealed class RefererOptions
{
    public bool Enabled { get; set; }
    public string AllowedDomain { get; set; } = "localhost,127.0.0.1,ruoyi.vip,www.ruoyi.vip";
}

public sealed class XssOptions
{
    public bool Enabled { get; set; } = true;
    public string Excludes { get; set; } = "/system/notice";
    public string UrlPatterns { get; set; } = "/system/*,/monitor/*,/tool/*";
}

public sealed class LogOptions
{
    public string Level { get; set; } = "info";
    public string Path { get; set; } = "storage/logs";
}

public sealed class MasterOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 3306;
    public string Username { get; set; } = "root";
    public string Password { get; set; } = "password";
    public string Database { get; set; } = "ry-vue";
    public int MaxOpenConns { get; set; } = 20;
    public int MaxIdleConns { get; set; } = 10;
    public int ConnMaxLifetime { get; set; } = 3600;
    public bool LogMode { get; set; }
}

public sealed class DatabaseOptions
{
    public MasterOptions Master { get; set; } = new();
}

public sealed class RedisPoolOptions
{
    public int MaxIdle { get; set; } = 8;
    public int MaxActive { get; set; } = 8;
}

public sealed class RedisOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 6379;
    public int Database { get; set; }
    public string Password { get; set; } = "";
    public int Timeout { get; set; } = 10;
    public RedisPoolOptions Pool { get; set; } = new();
}

public sealed class TokenOptions
{
    public string Header { get; set; } = "Authorization";
    public string Secret { get; set; } = "abcdefghijklmnopqrstuvwxyz";
    public int ExpireTime { get; set; } = 30;
}

public sealed class AppSettings
{
    public RuoyiOptions Ruoyi { get; set; } = new();
    public ServerOptions Server { get; set; } = new();
    public UserOptions User { get; set; } = new();
    public RefererOptions Referer { get; set; } = new();
    public XssOptions Xss { get; set; } = new();
    public LogOptions Log { get; set; } = new();
    public DatabaseOptions Database { get; set; } = new();
    public RedisOptions Redis { get; set; } = new();
    public TokenOptions Token { get; set; } = new();
}

/// <summary>全局配置（对应 Go 版 config.AppConfig / DbConfig / RedisConfig / TokenConfig）。</summary>
public static class AppConfig
{
    public static AppSettings Current { get; private set; } = new();

    private static bool _loaded;

    /// <summary>加载配置：默认值 -> .env（已由 Program 用 DotNetEnv 载入环境变量）-> 系统环境变量。</summary>
    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;

        var s = new AppSettings();
        var r = s.Ruoyi;
        r.Name = Env("APP_NAME", r.Name);
        r.Version = Env("APP_VERSION", r.Version);
        r.CopyrightYear = Env("APP_COPYRIGHT_YEAR", r.CopyrightYear);
        r.Profile = Env("APP_PROFILE", r.Profile);
        r.AddressEnabled = EnvBool("APP_ADDRESS_ENABLED", r.AddressEnabled);
        r.CaptchaType = Env("APP_CAPTCHA_TYPE", r.CaptchaType);
        s.Server.Port = EnvInt("SERVER_PORT", s.Server.Port);
        s.User.Password.MaxRetryCount = EnvInt("PASSWORD_MAX_RETRY_COUNT", s.User.Password.MaxRetryCount);
        s.User.Password.LockTime = EnvInt("PASSWORD_LOCK_TIME", s.User.Password.LockTime);
        s.Referer.Enabled = EnvBool("REFERER_ENABLED", s.Referer.Enabled);
        s.Referer.AllowedDomain = Env("REFERER_ALLOWED_DOMAINS", s.Referer.AllowedDomain);
        s.Xss.Enabled = EnvBool("XSS_ENABLED", s.Xss.Enabled);
        s.Xss.Excludes = Env("XSS_EXCLUDES", s.Xss.Excludes);
        s.Xss.UrlPatterns = Env("XSS_URL_PATTERNS", s.Xss.UrlPatterns);
        s.Log.Level = Env("LOG_LEVEL", s.Log.Level);
        s.Log.Path = Env("LOG_PATH", s.Log.Path);

        var m = s.Database.Master;
        m.Host = Env("DB_HOST", m.Host);
        m.Port = EnvInt("DB_PORT", m.Port);
        m.Database = Env("DB_DATABASE", m.Database);
        m.Username = Env("DB_USERNAME", m.Username);
        m.Password = Env("DB_PASSWORD", m.Password);
        m.MaxOpenConns = EnvInt("DB_MAX_OPEN_CONNS", m.MaxOpenConns);
        m.MaxIdleConns = EnvInt("DB_MAX_IDLE_CONNS", m.MaxIdleConns);
        m.ConnMaxLifetime = EnvInt("DB_CONN_MAX_LIFETIME", m.ConnMaxLifetime);
        m.LogMode = EnvBool("DB_LOG_MODE", m.LogMode);

        s.Redis.Host = Env("REDIS_HOST", s.Redis.Host);
        s.Redis.Port = EnvInt("REDIS_PORT", s.Redis.Port);
        s.Redis.Database = EnvInt("REDIS_DATABASE", s.Redis.Database);
        s.Redis.Password = Env("REDIS_PASSWORD", s.Redis.Password);
        s.Redis.Timeout = EnvInt("REDIS_TIMEOUT", s.Redis.Timeout);
        s.Redis.Pool.MaxIdle = EnvInt("REDIS_POOL_MAX_IDLE", s.Redis.Pool.MaxIdle);
        s.Redis.Pool.MaxActive = EnvInt("REDIS_POOL_MAX_ACTIVE", s.Redis.Pool.MaxActive);

        s.Token.Header = Env("TOKEN_HEADER", s.Token.Header);
        s.Token.Secret = Env("TOKEN_SECRET", s.Token.Secret);
        s.Token.ExpireTime = EnvInt("TOKEN_EXPIRE_TIME", s.Token.ExpireTime);

        Current = s;
    }

    private static string Env(string key, string fallback)
    {
        var v = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrWhiteSpace(v) ? fallback : v;
    }

    private static int EnvInt(string key, int fallback)
    {
        var v = Environment.GetEnvironmentVariable(key);
        return int.TryParse(v, out var n) ? n : fallback;
    }

    private static bool EnvBool(string key, bool fallback)
    {
        var v = Environment.GetEnvironmentVariable(key);
        if (string.IsNullOrWhiteSpace(v)) return fallback;
        return v.Trim().ToLowerInvariant() switch
        {
            "1" or "true" or "yes" or "on" or "y" => true,
            "0" or "false" or "no" or "off" or "n" => false,
            _ => fallback
        };
    }
}
