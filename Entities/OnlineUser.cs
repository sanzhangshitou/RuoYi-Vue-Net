// 在线用户视图对象（对应 Java 版 SysUserOnline / Go 版 app/Entities/online_user.go）。
namespace RuoYi.Entities;

public sealed class OnlineUser
{
    /// <summary>会话编号。</summary>
    public string TokenId { get; set; } = "";

    /// <summary>部门名称。</summary>
    public string DeptName { get; set; } = "";

    /// <summary>用户名称。</summary>
    public string UserName { get; set; } = "";

    /// <summary>登录 IP 地址。</summary>
    public string Ipaddr { get; set; } = "";

    /// <summary>登录地址。</summary>
    public string LoginLocation { get; set; } = "";

    /// <summary>浏览器类型。</summary>
    public string Browser { get; set; } = "";

    /// <summary>操作系统。</summary>
    public string Os { get; set; } = "";

    /// <summary>登录时间（毫秒时间戳）。</summary>
    public long LoginTime { get; set; }
}
