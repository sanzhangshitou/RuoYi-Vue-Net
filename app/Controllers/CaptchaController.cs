// 验证码控制器（对应 Java 版 CaptchaController / Go 版 captcha_controller）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Config;
using RuoYi.Infrastructure;
using RuoYi.Services;

[ApiController]
public sealed class CaptchaController : ControllerBase
{
    /// <summary>验证码有效期（分钟）。</summary>
    private const int CaptchaExpiration = 2;

    [HttpGet("/captchaImage")]
    public AjaxResult Image()
    {
        var uuid = Ids.NewUuid();
        string code;
        string img;

        if (AppConfig.Current.Ruoyi.CaptchaType == "math")
        {
            var (expr, answer) = CaptchaService.MathCaptcha();
            code = answer;
            img = CaptchaService.Render(expr);
        }
        else
        {
            var (charCode, charImg) = CaptchaService.CharCaptcha();
            code = charCode;
            img = charImg;
        }

        Cache.SetString(TokenService.CaptchaCodeKey + uuid, code, CaptchaExpiration);

        return AjaxResult.Success()
            .With("captchaEnabled", ConfigService.SelectCaptchaEnabled())
            .With("uuid", uuid)
            .With("img", img);
    }
}
