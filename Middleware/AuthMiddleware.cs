// 认证与权限中间件（对应 Java 版 JwtAuthenticationTokenFilter + @PreAuthorize）。
namespace RuoYi.Middleware;

using RuoYi.Attributes;
using RuoYi.Auth;
using RuoYi.Common;

public static class CurrentUser
{
    private const string Key = "LOGIN_USER";

    public static void Set(HttpContext ctx, LoginUser user) => ctx.Items[Key] = user;

    public static LoginUser? Get(HttpContext? ctx) =>
        ctx is not null && ctx.Items.TryGetValue(Key, out var v) ? v as LoginUser : null;

    public static LoginUser Require(HttpContext ctx) =>
        Get(ctx) ?? throw new BizException("认证失败，无法访问系统资源", 401);
}

/// <summary>JWT 认证：解析 token、从 Redis 加载登录用户、自动续期。</summary>
public sealed class AuthMiddleware
{
    private readonly RequestDelegate _next;

    private static readonly string[] Whitelist = { "/", "/login", "/register", "/captchaImage" };

    public AuthMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var path = ctx.Request.Path.Value ?? "";
        if (HttpMethods.IsOptions(ctx.Request.Method) ||
            Whitelist.Contains(path) ||
            path.StartsWith("/profile/", StringComparison.OrdinalIgnoreCase))
        {
            await _next(ctx);
            return;
        }

        var loginUser = TokenService.GetLoginUser(ctx);
        if (loginUser is null)
        {
            ctx.Response.StatusCode = StatusCodes.Status200OK;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            await ctx.Response.WriteAsJsonAsync(new AjaxResult
            {
                Code = 401,
                Msg = "请求访问：" + ctx.Request.Path + ctx.Request.QueryString + "，认证失败，无法访问系统资源"
            });
            return;
        }

        TokenService.VerifyToken(loginUser);
        CurrentUser.Set(ctx, loginUser);
        await _next(ctx);
    }
}

/// <summary>权限校验（读取 endpoint 上的 RequiresPermissionAttribute）。</summary>
public sealed class PermissionMiddleware
{
    private readonly RequestDelegate _next;

    public PermissionMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var endpoint = ctx.GetEndpoint();
        var attrs = endpoint?.Metadata.GetOrderedMetadata<RequiresPermissionAttribute>();
        if (attrs is { Count: > 0 })
        {
            var loginUser = CurrentUser.Get(ctx);
            if (loginUser is null)
            {
                ctx.Response.StatusCode = StatusCodes.Status200OK;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                await ctx.Response.WriteAsJsonAsync(new AjaxResult { Code = 401, Msg = "认证失败，无法访问系统资源" });
                return;
            }
            var granted = attrs.Any(a => a.Permissions.Any(loginUser.HasPermission));
            if (!granted)
            {
                ctx.Response.StatusCode = StatusCodes.Status200OK;
                ctx.Response.ContentType = "application/json; charset=utf-8";
                await ctx.Response.WriteAsJsonAsync(new AjaxResult { Code = 403, Msg = "没有权限，请联系管理员授权" });
                return;
            }
        }
        await _next(ctx);
    }
}
