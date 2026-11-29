// 令牌服务（对应 Java 版 TokenService / Go 版 auth.TokenService）。
namespace RuoYi.Auth;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using RuoYi.Common;
using RuoYi.Config;
using RuoYi.Infrastructure;

public static class TokenService
{
    public const string LoginTokenKey = "login_tokens:";
    public const string CaptchaCodeKey = "captcha_codes:";
    public const string SysConfigKey = "sys_config:";
    public const string SysDictKey = "sys_dict:";
    public const string RepeatSubmitKey = "repeat_submit:";
    public const string RateLimitKey = "rate_limit:";
    public const string PwdErrCntKey = "pwd_err_cnt:";

    public const string TokenPrefix = "Bearer ";
    public const string LoginUserKeyClaim = "login_user_key";
    public const string AllPermission = "*:*:*";
    public const string SuperAdminRole = "admin";

    private const long RefreshThresholdMs = 20 * 60 * 1000;

    private static SymmetricSecurityKey SigningKey()
    {
        var raw = Encoding.UTF8.GetBytes(AppConfig.Current.Token.Secret);
        var hash = SHA512.HashData(raw);
        return new SymmetricSecurityKey(hash);
    }

    /// <summary>创建令牌（对应 createToken）。</summary>
    public static string CreateToken(LoginUser loginUser, HttpContext ctx)
    {
        var uuid = Ids.NewUuid();
        loginUser.Token = uuid;
        SetUserAgent(loginUser, ctx);
        RefreshToken(loginUser);

        var claims = new[]
        {
            new Claim(LoginUserKeyClaim, uuid),
            new Claim("sub", loginUser.User?.UserName ?? "")
        };
        var jwt = new JwtSecurityToken(claims: claims,
            signingCredentials: new SigningCredentials(SigningKey(), SecurityAlgorithms.HmacSha512));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    /// <summary>获取当前登录用户（对应 getLoginUser）。</summary>
    public static LoginUser? GetLoginUser(HttpContext ctx)
    {
        var token = GetRawToken(ctx);
        if (string.IsNullOrEmpty(token)) return null;

        string? uuid;
        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = false,
                RequireExpirationTime = false,
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = SigningKey(),
                ClockSkew = TimeSpan.Zero
            };
            var principal = handler.ValidateToken(token, parameters, out _);
            uuid = principal.FindFirst(LoginUserKeyClaim)?.Value;
        }
        catch
        {
            return null;
        }

        if (string.IsNullOrEmpty(uuid)) return null;
        return Cache.GetObject<LoginUser>(LoginTokenKey + uuid);
    }

    public static void DelLoginUser(string? token)
    {
        if (!string.IsNullOrEmpty(token)) Cache.Delete(LoginTokenKey + token);
    }

    /// <summary>剩余不足 20 分钟自动续期（对应 verifyToken）。</summary>
    public static void VerifyToken(LoginUser loginUser)
    {
        var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        if (loginUser.ExpireTime - now <= RefreshThresholdMs)
        {
            RefreshToken(loginUser);
        }
    }

    /// <summary>刷新令牌有效期（对应 refreshToken）。</summary>
    public static void RefreshToken(LoginUser loginUser)
    {
        var now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        loginUser.LoginTime = now;
        loginUser.ExpireTime = now + (long)AppConfig.Current.Token.ExpireTime * 60 * 1000;
        Cache.SetObject(LoginTokenKey + loginUser.Token, loginUser, AppConfig.Current.Token.ExpireTime);
    }

    public static void SetUserAgent(LoginUser loginUser, HttpContext ctx)
    {
        var ua = ctx.Request.Headers.UserAgent.ToString();
        var ip = HttpUtil.GetIpAddr(ctx);
        loginUser.Ipaddr = ip;
        loginUser.LoginLocation = HttpUtil.RealAddressByIp(ip);
        loginUser.Browser = UserAgentUtil.Browser(ua);
        loginUser.Os = UserAgentUtil.OperatingSystem(ua);
    }

    /// <summary>从请求中提取裸 token。</summary>
    public static string GetRawToken(HttpContext ctx)
    {
        var token = ctx.Request.Headers[AppConfig.Current.Token.Header].ToString();
        if (token.Length > TokenPrefix.Length && token.StartsWith(TokenPrefix, StringComparison.Ordinal))
        {
            token = token[TokenPrefix.Length..];
        }
        return token;
    }

    /// <summary>角色权限变更后刷新所有持有该角色的在线用户（对应 refreshPermissionByRoleId）。</summary>
    public static void RefreshPermissionByRoleId(long roleId)
    {
        foreach (var key in Cache.Keys(LoginTokenKey + "*"))
        {
            var loginUser = Cache.GetObject<LoginUser>(key);
            if (loginUser?.User is null || loginUser.User.IsAdmin()) continue;
            if (loginUser.User.Roles is null || loginUser.User.Roles.All(r => r.RoleId != roleId)) continue;
            loginUser.Permissions = PermissionService.GetMenuPermission(loginUser.User);
            RefreshToken(loginUser);
        }
    }
}
