// 在线用户业务（对应 Go 版 app/Services/Monitor/online_user_service.go / Java 版 SysUserOnlineServiceImpl）。
namespace RuoYi.Services;

using RuoYi.Auth;
using RuoYi.Entities;
using RuoYi.Infrastructure;

public static class OnlineUserService
{
    /// <summary>查询在线用户列表（从 Redis login_tokens:* 读取，支持 ipaddr / userName 过滤）。</summary>
    public static List<OnlineUser> List(string? ipaddr, string? userName)
    {
        var list = new List<OnlineUser>();
        foreach (var key in Cache.Keys(TokenService.LoginTokenKey + "*"))
        {
            var loginUser = Cache.GetObject<LoginUser>(key);
            if (loginUser is null) continue;

            OnlineUser? online;
            if (!string.IsNullOrEmpty(ipaddr) && !string.IsNullOrEmpty(userName))
            {
                online = SelectOnlineByInfo(ipaddr, userName, loginUser);
            }
            else if (!string.IsNullOrEmpty(ipaddr))
            {
                online = SelectOnlineByIpaddr(ipaddr, loginUser);
            }
            else if (!string.IsNullOrEmpty(userName) && loginUser.User is not null)
            {
                online = SelectOnlineByUserName(userName, loginUser);
            }
            else
            {
                online = LoginUserToUserOnline(loginUser);
            }

            if (online is not null) list.Add(online);
        }
        // 对应 Collections.reverse
        list.Reverse();
        return list;
    }

    /// <summary>通过登录地址查询信息（对应 selectOnlineByIpaddr）。</summary>
    public static OnlineUser? SelectOnlineByIpaddr(string ipaddr, LoginUser user) =>
        ipaddr == user.Ipaddr ? LoginUserToUserOnline(user) : null;

    /// <summary>通过用户名称查询信息（对应 selectOnlineByUserName）。</summary>
    public static OnlineUser? SelectOnlineByUserName(string userName, LoginUser user) =>
        user.User is not null && userName == user.User.UserName ? LoginUserToUserOnline(user) : null;

    /// <summary>通过登录地址 / 用户名称查询信息（对应 selectOnlineByInfo）。</summary>
    public static OnlineUser? SelectOnlineByInfo(string ipaddr, string userName, LoginUser user) =>
        user.User is not null && ipaddr == user.Ipaddr && userName == user.User.UserName
            ? LoginUserToUserOnline(user)
            : null;

    /// <summary>设置在线用户信息（对应 loginUserToUserOnline）。</summary>
    public static OnlineUser? LoginUserToUserOnline(LoginUser? user)
    {
        if (user?.User is null) return null;
        return new OnlineUser
        {
            TokenId = user.Token,
            UserName = user.User.UserName,
            Ipaddr = user.Ipaddr,
            LoginLocation = user.LoginLocation,
            Browser = user.Browser,
            Os = user.Os,
            LoginTime = user.LoginTime,
            DeptName = user.User.Dept?.DeptName ?? ""
        };
    }
}
