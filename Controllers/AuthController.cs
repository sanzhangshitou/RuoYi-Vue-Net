// 认证 / 会话控制器（对应 Java 版 SysLoginController + SysIndexController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Middleware;
using RuoYi.Services;

[ApiController]
public sealed class AuthController : ControllerBase
{
    [HttpPost("/login")]
    public async Task<AjaxResult> Login([FromBody] LoginService.LoginBody? body)
    {
        if (body is null || string.IsNullOrEmpty(body.Username) || string.IsNullOrEmpty(body.Password))
        {
            throw new BizException("用户名/密码必须填写");
        }
        var token = await LoginService.LoginAsync(body, HttpContext);
        return AjaxResult.Success().With("token", token);
    }

    [HttpPost("/logout")]
    public AjaxResult Logout()
    {
        var loginUser = CurrentUser.Get(HttpContext);
        if (loginUser is not null)
        {
            AsyncLogger.LogoutRecord(loginUser.User?.UserName ?? "", loginUser.Ipaddr, loginUser.LoginLocation,
                loginUser.Browser, loginUser.Os);
            TokenService.DelLoginUser(loginUser.Token);
        }
        return AjaxResult.Success("退出成功");
    }

    [HttpGet("/getInfo")]
    public async Task<AjaxResult> GetInfo()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        var user = loginUser.User ?? throw new BizException("认证失败，无法访问系统资源", 401);

        var roles = PermissionService.GetRolePermission(user);
        var permissions = PermissionService.GetMenuPermission(user);
        if (!SamePermissions(loginUser.Permissions, permissions))
        {
            loginUser.Permissions = permissions;
            TokenService.RefreshToken(loginUser);
        }

        var ajax = AjaxResult.Success();
        ajax.With("user", user);
        ajax.With("roles", roles);
        ajax.With("permissions", permissions);
        ajax.With("pwdChrtype", StringUtil.Nvl(ConfigService.SelectConfigByKey("sys.account.chrtype"), "0"));
        ajax.With("isDefaultModifyPwd", InitPasswordIsModify(user.PwdUpdateDate));
        ajax.With("isPasswordExpired", PasswordIsExpiration(user.PwdUpdateDate));
        return ajax;
    }

    [HttpGet("/getRouters")]
    public async Task<AjaxResult> GetRouters()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        var menus = await MenuService.SelectMenuTreeByUserIdAsync(loginUser.UserId);
        return AjaxResult.SuccessData(MenuService.BuildMenus(menus));
    }

    [HttpPost("/unlockscreen")]
    public async Task<AjaxResult> UnlockScreen([FromBody] UnlockBody? body)
    {
        var password = body?.Password ?? "";
        if (password.Length == 0)
        {
            return AjaxResult.Error("密码不能为空");
        }
        var loginUser = CurrentUser.Require(HttpContext);
        var user = await Repositories.UserRepository.SelectUserByUserNameAsync(loginUser.User?.UserName ?? "");
        if (user is null)
        {
            return AjaxResult.Error("服务器超时，请重新登录");
        }
        if (!PasswordService.Matches(password, user.Password ?? ""))
        {
            return AjaxResult.Error("密码错误，请重新输入");
        }
        return AjaxResult.Success("解锁成功");
    }

    [HttpPost("/register")]
    public async Task<AjaxResult> Register([FromBody] RegisterService.RegisterBody? body)
    {
        if (body is null)
        {
            throw new BizException("注册信息不完整");
        }
        if (ConfigService.SelectConfigByKey("sys.account.registerUser") != "true")
        {
            throw new BizException("当前系统没有开启注册功能！");
        }
        var msg = await RegisterService.RegisterAsync(body, HttpContext);
        return msg.Length > 0 ? AjaxResult.Error(msg) : AjaxResult.Success();
    }

    public sealed class UnlockBody
    {
        public string? Password { get; set; }
    }

    private static bool SamePermissions(List<string> current, List<string> latest)
    {
        if (current.Count != latest.Count) return false;
        var set = latest.ToHashSet();
        return current.All(set.Contains);
    }

    private static int ToInt(string s) => int.TryParse(s, out var n) ? n : 0;

    private static bool InitPasswordIsModify(DateTime? pwdUpdateDate)
    {
        var initPasswordModify = ToInt(ConfigService.SelectConfigByKey("sys.account.initPasswordModify"));
        return initPasswordModify == 1 && pwdUpdateDate is null;
    }

    private static bool PasswordIsExpiration(DateTime? pwdUpdateDate)
    {
        var days = ToInt(ConfigService.SelectConfigByKey("sys.account.passwordValidateDays"));
        if (days <= 0) return false;
        if (pwdUpdateDate is null) return true;
        return Ids.DaysBetween(DateTime.Now, pwdUpdateDate.Value) > days;
    }
}
