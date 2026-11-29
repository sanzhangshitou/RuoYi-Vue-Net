// 字符串与常量工具（对应 Go 版 Support/text）。
namespace RuoYi.Common;

public static class StringUtil
{
    public const int UsernameMinLength = 2;
    public const int UsernameMaxLength = 20;
    public const int PasswordMinLength = 5;
    public const int PasswordMaxLength = 20;

    public const string Username = "username";
    public const string Password = "password";

    public const string Unique = "0";
    public const string NotUnique = "1";
    public const string Yes = "Y";
    public const string No = "N";

    public const string DeptNormal = "0";
    public const string DeptDisable = "1";
    public const string RoleDisable = "1";
    public const string PostDisable = "1";

    public static bool IsEmpty(string? s) => string.IsNullOrWhiteSpace(s);

    public static bool IsNotEmpty(string? s) => !IsEmpty(s);

    public static string Nvl(string? s, string def) => IsEmpty(s) ? def : s!;

    public static bool UsernameValid(string s) =>
        System.Text.RegularExpressions.Regex.IsMatch(s, @"^[a-zA-Z][a-zA-Z0-9_]{1,19}$");

    public static bool PhoneValid(string s) =>
        System.Text.RegularExpressions.Regex.IsMatch(s, @"^1[3-9]\d{9}$");

    public static bool EmailValid(string s) =>
        System.Text.RegularExpressions.Regex.IsMatch(s, @"^[\w.-]+@[\w-]+(\.[\w-]+)+$");
}

/// <summary>用户代理解析（对应 Java UserAgentUtils / Go useragent 包）。</summary>
public static class UserAgentUtil
{
    public static string Browser(string? userAgent)
    {
        var ua = (userAgent ?? "").ToLowerInvariant();
        if (ua.Contains("edg/")) return "Edge";
        if (ua.Contains("opr/") || ua.Contains("opera")) return "Opera";
        if (ua.Contains("chrome")) return "Chrome";
        if (ua.Contains("safari") && !ua.Contains("chrome")) return "Safari";
        if (ua.Contains("firefox")) return "Firefox";
        if (ua.Contains("msie") || ua.Contains("trident")) return "Internet Explorer";
        return "Unknown";
    }

    public static string OperatingSystem(string? userAgent)
    {
        var ua = (userAgent ?? "").ToLowerInvariant();
        if (ua.Contains("windows")) return "Windows";
        if (ua.Contains("mac os x") || ua.Contains("macintosh")) return "Mac OS";
        if (ua.Contains("android")) return "Android";
        if (ua.Contains("iphone") || ua.Contains("ipad") || ua.Contains("ios")) return "iOS";
        if (ua.Contains("linux")) return "Linux";
        return "Unknown";
    }
}
