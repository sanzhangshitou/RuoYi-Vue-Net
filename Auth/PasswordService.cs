// 密码校验与权限计算（对应 Java 版 SysPasswordService / SysPermissionService，Go 版 auth 同功能）。
namespace RuoYi.Auth;

using RuoYi.Common;
using RuoYi.Config;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Services;

public static class PasswordService
{
    public static bool Matches(string rawPassword, string encoded)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(rawPassword, encoded);
        }
        catch
        {
            return false;
        }
    }

    public static string EncryptPassword(string raw) => BCrypt.Net.BCrypt.HashPassword(raw, workFactor: 10);

    /// <summary>校验密码错误次数并比对密码（对应 SysPasswordService.validate）。</summary>
    public static void Validate(SysUser user, string username, string password)
    {
        var cfg = AppConfig.Current.User.Password;
        var key = TokenService.PwdErrCntKey + username;

        var retryCount = 0;
        var cached = Cache.GetString(key);
        if (!string.IsNullOrEmpty(cached)) int.TryParse(cached, out retryCount);

        if (retryCount >= cfg.MaxRetryCount)
        {
            throw new BizException(I18n.Message("user.password.retry.limit.exceed", cfg.MaxRetryCount, cfg.LockTime));
        }
        if (!Matches(password, user.Password ?? ""))
        {
            Cache.SetString(key, (retryCount + 1).ToString(), cfg.LockTime);
            throw new BizException(I18n.Message("user.password.not.match"));
        }
        Cache.Delete(key);
    }
}

public static class PermissionService
{
    /// <summary>获取角色数据权限（对应 getRolePermission）。</summary>
    public static List<string> GetRolePermission(SysUser user)
    {
        if (user.IsAdmin()) return new List<string> { TokenService.SuperAdminRole };
        return MenuService.SelectRolePermissionByUserId(user.UserId);
    }

    /// <summary>获取菜单数据权限（对应 getMenuPermission）。</summary>
    public static List<string> GetMenuPermission(SysUser user)
    {
        var perms = new List<string>();
        if (user.IsAdmin())
        {
            perms.Add(TokenService.AllPermission);
            return perms;
        }
        if (user.Roles is { Count: > 0 })
        {
            for (var i = 0; i < user.Roles.Count; i++)
            {
                var role = user.Roles[i];
                if (role.Status == "0" && !role.IsAdmin())
                {
                    var rolePerms = MenuService.SelectMenuPermsByRoleId(role.RoleId);
                    role.Permissions = rolePerms;
                    perms.AddRange(rolePerms);
                }
            }
        }
        else
        {
            perms.AddRange(MenuService.SelectMenuPermsByUserId(user.UserId));
        }
        return perms;
    }
}
