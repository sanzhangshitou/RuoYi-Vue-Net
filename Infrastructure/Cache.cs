// Redis 缓存（对应 Go 版 Infrastructure/redisx）。
namespace RuoYi.Infrastructure;

using System.Text.Json;
using RuoYi.Config;
using StackExchange.Redis;

public static class Cache
{
    private static ConnectionMultiplexer? _mux;
    private static IDatabase? _db;

    private static readonly JsonSerializerOptions JsonOpt = new(JsonSerializerDefaults.Web);

    public static void Init()
    {
        var c = AppConfig.Current.Redis;
        var options = new ConfigurationOptions
        {
            AbortOnConnectFail = false,
            ConnectTimeout = Math.Max(c.Timeout, 3) * 1000,
            DefaultDatabase = c.Database,
            Password = string.IsNullOrEmpty(c.Password) ? null : c.Password,
        };
        options.EndPoints.Add(c.Host, c.Port);
        _mux = ConnectionMultiplexer.Connect(options);
        _db = _mux.GetDatabase(c.Database);
    }

    public static IDatabase Db => _db ?? throw new InvalidOperationException("Redis 未初始化");

    public static string? GetString(string key) => Db.StringGet(key) is { HasValue: true } v ? v.ToString() : null;

    public static void SetString(string key, string value, int? expireMinutes = null)
    {
        if (expireMinutes is > 0)
        {
            Db.StringSet(key, value, TimeSpan.FromMinutes(expireMinutes.Value));
        }
        else
        {
            Db.StringSet(key, value);
        }
    }

    public static T? GetObject<T>(string key) where T : class
    {
        var json = GetString(key);
        return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<T>(json, JsonOpt);
    }

    public static void SetObject<T>(string key, T value, int? expireMinutes = null)
    {
        SetString(key, JsonSerializer.Serialize(value, JsonOpt), expireMinutes);
    }

    public static bool Exists(string key) => Db.KeyExists(key);

    public static void Delete(params string[] keys)
    {
        if (keys.Length == 0) return;
        Db.KeyDelete(keys.Select(k => (RedisKey)k).ToArray());
    }

    public static IEnumerable<string> Keys(string pattern)
    {
        if (_mux is null) return Array.Empty<string>();
        foreach (var server in _mux.GetServers().Where(s => s.IsConnected))
        {
            try
            {
                return server.Keys(pattern: pattern).Select(k => k.ToString()).ToList();
            }
            catch
            {
                // 忽略单个节点异常
            }
        }
        return Array.Empty<string>();
    }

    /// <summary>固定窗口自增（对应 Go 版 redisx.Incr）。</summary>
    public static long Incr(string key, int expireSeconds)
    {
        var v = Db.StringIncrement(key);
        if (v == 1 && expireSeconds > 0)
        {
            Db.KeyExpire(key, TimeSpan.FromSeconds(expireSeconds));
        }
        return v;
    }
}
