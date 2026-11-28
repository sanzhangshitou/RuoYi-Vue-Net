// 登录校验（对应 Java 版 SysLoginService / Go 版 auth.LoginService）。
namespace RuoYi.Auth;

using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;
using RuoYi.Services;

public static class LoginService
{
    public const string LoginSuccess = "Success";
    public const string LoginFail = "Error";
    public const string Logout = "Logout";
    public const string Register = "Register";

    private const string StatusDisable = "1";
    private const string DelDeleted = "2";

    public sealed class LoginBody
    {
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? Code { get; set; }
        public string? Uuid { get; set; }
    }

    /// <summary>登录验证（对应 SysLoginService.login），返回 token。</summary>
    public static async Task<string> LoginAsync(LoginBody body, HttpContext ctx)
    {
        var username = body.Username ?? "";
        var password = body.Password ?? "";

        ValidateCaptcha(username, body.Code, body.Uuid, ctx);
        LoginPreCheck(username, password, ctx);

        var ip = HttpUtil.GetIpAddr(ctx);
        var user = await UserRepository.SelectUserByUserNameAsync(username);
        if (user is null)
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.not.exists"));
            throw new BizException(I18n.Message("user.not.exists"));
        }
        if (user.DelFlag == DelDeleted)
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.password.delete"));
            throw new BizException(I18n.Message("user.password.delete"));
        }
        if (user.Status == StatusDisable)
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.blocked"));
            throw new BizException(I18n.Message("user.blocked"));
        }
        try
        {
            PasswordService.Validate(user, username, password);
        }
        catch
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.password.not.match"));
            throw;
        }

        var loginUser = new LoginUser
        {
            UserId = user.UserId,
            DeptId = user.DeptId,
            Permissions = PermissionService.GetMenuPermission(user),
            User = user
        };
        RecordLogin(ctx, username, LoginSuccess, I18n.Message("user.login.success"));
        await UserRepository.UpdateLoginInfoAsync(user.UserId, ip, DateTime.Now);

        return TokenService.CreateToken(loginUser, ctx);
    }

    /// <summary>验证码校验（对应 validateCaptcha）。</summary>
    public static void ValidateCaptcha(string username, string? code, string? uuid, HttpContext ctx)
    {
        if (!ConfigService.SelectCaptchaEnabled()) return;

        var verifyKey = TokenService.CaptchaCodeKey + (uuid ?? "");
        var expected = Cache.GetString(verifyKey);
        if (string.IsNullOrEmpty(expected))
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.jcaptcha.expire"));
            throw new BizException(I18n.Message("user.jcaptcha.expire"));
        }
        Cache.Delete(verifyKey);
        if (!string.Equals(code, expected, StringComparison.OrdinalIgnoreCase))
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.jcaptcha.error"));
            throw new BizException(I18n.Message("user.jcaptcha.error"));
        }
    }

    /// <summary>登录前置校验（对应 loginPreCheck：空值/长度/IP 黑名单）。</summary>
    public static void LoginPreCheck(string username, string password, HttpContext ctx)
    {
        var ip = HttpUtil.GetIpAddr(ctx);

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("not.null"));
            throw new BizException(I18n.Message("user.not.exists"));
        }
        if (password.Length < StringUtil.PasswordMinLength || password.Length > StringUtil.PasswordMaxLength)
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.password.not.match"));
            throw new BizException(I18n.Message("user.password.not.match"));
        }
        if (username.Length < StringUtil.UsernameMinLength || username.Length > StringUtil.UsernameMaxLength)
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("user.password.not.match"));
            throw new BizException(I18n.Message("user.password.not.match"));
        }

        var blackStr = ConfigService.SelectConfigByKey("sys.login.blackIPList");
        if (HttpUtil.IsMatchedIp(blackStr, ip))
        {
            RecordLogin(ctx, username, LoginFail, I18n.Message("login.blocked"));
            throw new BizException(I18n.Message("login.blocked"));
        }
    }

    public static void RecordLogin(HttpContext ctx, string username, string status, string message)
    {
        var ua = ctx.Request.Headers.UserAgent.ToString();
        AsyncLogger.RecordLogininfor(username, status, message, HttpUtil.GetIpAddr(ctx),
            UserAgentUtil.Browser(ua), UserAgentUtil.OperatingSystem(ua));
    }
}
