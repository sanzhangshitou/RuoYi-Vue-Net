// 参数配置业务（对应 Java 版 SysConfigServiceImpl / Go 版 ConfigService）。
namespace RuoYi.Services;

using RuoYi.Infrastructure;
using RuoYi.Repositories;

public static partial class ConfigService
{
    /// <summary>是否开启验证码（对应 SysConfigServiceImpl.selectCaptchaEnabled：缺失时默认开启）。</summary>
    public static bool SelectCaptchaEnabled()
    {
        var v = SelectConfigByKey("sys.account.captchaEnabled");
        return string.IsNullOrEmpty(v) || v == "true";
    }

    /// <summary>根据键查询参数值（带缓存，对应 @Cacheable）。</summary>
    public static string SelectConfigByKey(string key)
    {
        var cacheKey = Auth.TokenService.SysConfigKey + key;
        var cached = Cache.GetString(cacheKey);
        if (cached != null) return cached;

        var value = ConfigRepository.SelectConfigByKeyAsync(key).GetAwaiter().GetResult() ?? "";
        if (value.Length > 0) Cache.SetString(cacheKey, value);
        return value;
    }

    /// <summary>清理参数缓存（对应 clearConfigCache）。</summary>
    public static void ClearConfigCache()
    {
        foreach (var key in Cache.Keys(Auth.TokenService.SysConfigKey + "*")) Cache.Delete(key);
    }

    /// <summary>刷新参数缓存（对应 resetConfigCache）。</summary>
    public static void ResetConfigCache() => ClearConfigCache();
}
