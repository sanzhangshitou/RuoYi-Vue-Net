// 登录用户身份权限（对应 Java 版 LoginUser / Go 版 auth.LoginUser）。
namespace RuoYi.Auth;

using RuoYi.Models;

public sealed class LoginUser
{
    public long UserId { get; set; }
    public long? DeptId { get; set; }

    /// <summary>用户唯一标识（缓存 key 的 uuid 部分）。</summary>
    public string Token { get; set; } = "";

    /// <summary>登录时间（毫秒时间戳）。</summary>
    public long LoginTime { get; set; }

    /// <summary>过期时间（毫秒时间戳）。</summary>
    public long ExpireTime { get; set; }

    public string Ipaddr { get; set; } = "";
    public string LoginLocation { get; set; } = "";
    public string Browser { get; set; } = "";
    public string Os { get; set; } = "";
    public List<string> Permissions { get; set; } = new();
    public SysUser? User { get; set; }

    public bool HasPermission(string permission) =>
        Permissions.Any(p => p == TokenService.AllPermission || p == permission);
}
