// HTTP 工具：客户端 IP、IP 归属地、黑名单匹配（对应 Go 版 Support/netx）。
namespace RuoYi.Common;

using System.Net;
using System.Net.Sockets;
using RuoYi.Config;

public static class HttpUtil
{
    private const string AddressUnknown = "XX XX";

    /// <summary>获取客户端 IP（对应 IpUtils.getIpAddr）。</summary>
    public static string GetIpAddr(HttpContext ctx)
    {
        var ip = "";
        var forwarded = ctx.Request.Headers["X-Forwarded-For"].ToString();
        if (!string.IsNullOrWhiteSpace(forwarded))
        {
            ip = forwarded.Split(',')[0].Trim();
        }
        if (string.IsNullOrWhiteSpace(ip))
        {
            ip = ctx.Request.Headers["X-Real-IP"].ToString();
        }
        if (string.IsNullOrWhiteSpace(ip))
        {
            ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "";
        }
        // 归一化本机 IPv6 回环地址（与 Java IpUtils 一致）
        if (ip is "0:0:0:0:0:0:0:1" or "::1") ip = "127.0.0.1";
        return ip.Length > 255 ? ip[..255] : ip;
    }

    /// <summary>是否内网 IP（对应 IpUtils.internalIp）。</summary>
    public static bool IsInternalIp(string? ip)
    {
        if (!IPAddress.TryParse(ip, out var addr)) return true;
        if (IPAddress.IsLoopback(addr) || addr.IsIPv6LinkLocal) return true;
        if (addr.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = addr.GetAddressBytes();
            return b[0] == 10
                   || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                   || (b[0] == 192 && b[1] == 168);
        }
        return addr.IsIPv6UniqueLocal;
    }

    /// <summary>根据 IP 获取归属地（对应 AddressUtils.getRealAddressByIP）。</summary>
    public static string RealAddressByIp(string ip)
    {
        if (IsInternalIp(ip)) return "内网IP";
        if (!AppConfig.Current.Ruoyi.AddressEnabled) return "内网IP";
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
            var json = client.GetStringAsync($"https://whois.pconline.com.cn/ipJson.jsp?ip={ip}&json=true").GetAwaiter().GetResult();
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            var city = doc.RootElement.TryGetProperty("city", out var c) ? c.GetString() ?? "" : "";
            var region = doc.RootElement.TryGetProperty("pro", out var p) ? p.GetString() ?? "" : "";
            if (city.Length == 0 && region.Length == 0) return AddressUnknown;
            if (city == "XX") return region;
            return $"{region} {city}".Trim();
        }
        catch
        {
            return AddressUnknown;
        }
    }

    /// <summary>判断 IP 是否匹配黑名单（分号分隔，支持 * 通配与 a-b 网段，对应 IpUtils.isMatchedIp）。</summary>
    public static bool IsMatchedIp(string? blackStr, string? ip)
    {
        if (string.IsNullOrWhiteSpace(blackStr) || string.IsNullOrWhiteSpace(ip)) return false;
        foreach (var raw in blackStr.Split(';'))
        {
            var part = raw.Trim();
            if (part.Length == 0) continue;
            if (part == ip) return true;
            if (IsIpWildCard(part) && IpInWildCard(part, ip)) return true;
            if (IsIpSegment(part) && IpInNet(part, ip)) return true;
        }
        return false;
    }

    private static bool IsIp(string s)
    {
        var parts = s.Split('.');
        if (parts.Length != 4) return false;
        return parts.All(p => p.Length is >= 1 and <= 3 && p.All(char.IsDigit));
    }

    private static bool IsIpWildCard(string s)
    {
        var parts = s.Split('.');
        if (parts.Length != 4) return false;
        for (var i = 0; i < 3; i++)
        {
            if (parts[i].Length is < 1 or > 3 || !parts[i].All(char.IsDigit)) return false;
        }
        return parts[3] == "*" || (parts[3].Length is >= 1 and <= 3 && parts[3].All(char.IsDigit));
    }

    private static bool IpInWildCard(string pattern, string ip)
    {
        var p = pattern.Split('.');
        var t = ip.Split('.');
        if (t.Length != 4) return false;
        for (var i = 0; i < p.Length; i++)
        {
            if (p[i] == "*") break;
            if (p[i] != t[i]) return false;
        }
        return true;
    }

    private static bool IsIpSegment(string s)
    {
        var idx = s.IndexOf('-');
        return idx > 0 && IsIp(s[..idx]) && IsIp(s[(idx + 1)..]);
    }

    private static bool IpInNet(string iparea, string ip)
    {
        var idx = iparea.IndexOf('-');
        if (idx <= 0 || !IsIp(ip)) return false;
        if (!TryIpToLong(iparea[..idx], out var start) ||
            !TryIpToLong(iparea[(idx + 1)..], out var end) ||
            !TryIpToLong(ip, out var target)) return false;
        if (start > end) (start, end) = (end, start);
        return target >= start && target <= end;
    }

    private static bool TryIpToLong(string s, out uint value)
    {
        value = 0;
        var parts = s.Split('.');
        if (parts.Length != 4) return false;
        foreach (var p in parts)
        {
            if (!byte.TryParse(p, out var b)) return false;
            value = (value << 8) | b;
        }
        return true;
    }
}
