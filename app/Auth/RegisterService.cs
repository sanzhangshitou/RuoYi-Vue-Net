// 注册服务（对应 Java 版 SysRegisterService / Go 版 auth.RegisterService）。
namespace RuoYi.Auth;

using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;
using RuoYi.Services;

public static class RegisterService
{
    public sealed class RegisterBody
    {
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string? ConfirmPassword { get; set; }
        public string? Code { get; set; }
        public string? Uuid { get; set; }
    }

    /// <summary>注册（对应 SysRegisterService.register），返回错误消息（空串表示成功）。</summary>
    public static async Task<string> RegisterAsync(RegisterBody body, HttpContext ctx)
    {
        var username = body.Username ?? "";
        var password = body.Password ?? "";
        var msg = "";

        if (ConfigService.SelectCaptchaEnabled())
        {
            ValidateCaptcha(body.Code, body.Uuid);
        }

        if (string.IsNullOrEmpty(username))
        {
            msg = "用户名不能为空";
        }
        else if (string.IsNullOrEmpty(password))
        {
            msg = "用户密码不能为空";
        }
        else if (username.Length < StringUtil.UsernameMinLength || username.Length > StringUtil.UsernameMaxLength)
        {
            msg = "账户长度必须在2到20个字符之间";
        }
        else if (password.Length < StringUtil.PasswordMinLength || password.Length > StringUtil.PasswordMaxLength)
        {
            msg = "密码长度必须在5到20个字符之间";
        }
        else
        {
            var existing = await UserRepository.SelectUserByUserNameAsync(username);
            if (existing is not null)
            {
                msg = "保存用户'" + username + "'失败，注册账号已存在";
            }
            else
            {
                var user = new SysUser
                {
                    UserName = username,
                    NickName = username,
                    Password = PasswordService.EncryptPassword(password),
                    PwdUpdateDate = DateTime.Now
                };
                if (await UserRepository.RegisterUserAsync(user))
                {
                    LoginService.RecordLogin(ctx, username, LoginService.Register, I18n.Message("user.register.success"));
                }
                else
                {
                    msg = "注册失败,请联系系统管理人员";
                }
            }
        }
        return msg;
    }

    private static void ValidateCaptcha(string? code, string? uuid)
    {
        var verifyKey = TokenService.CaptchaCodeKey + (uuid ?? "");
        var expected = Cache.GetString(verifyKey);
        Cache.Delete(verifyKey);
        if (string.IsNullOrEmpty(expected)) throw new BizException(I18n.Message("user.jcaptcha.expire"));
        if (!string.Equals(code, expected, StringComparison.OrdinalIgnoreCase))
        {
            throw new BizException(I18n.Message("user.jcaptcha.error"));
        }
    }
}
