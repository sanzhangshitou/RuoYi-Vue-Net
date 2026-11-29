// XSS 过滤（对应 Java 版 XssFilter + XssHttpServletRequestWrapper，Go 版 middleware.XssFilter）。
namespace RuoYi.Middleware;

using System.Text;
using RuoYi.Config;

public sealed class XssMiddleware
{
    private readonly RequestDelegate _next;

    public XssMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var cfg = AppConfig.Current.Xss;
        if (!cfg.Enabled)
        {
            await _next(ctx);
            return;
        }

        var path = ctx.Request.Path.Value ?? "";
        if (cfg.Excludes.Split(',').Select(s => s.Trim()).Any(ex => ex.Length > 0 && ex == path))
        {
            await _next(ctx);
            return;
        }

        var matched = false;
        foreach (var raw in cfg.UrlPatterns.Split(','))
        {
            var p = raw.Trim();
            if (p.Length == 0) continue;
            if (p.EndsWith("/*") && path.StartsWith(p[..^2], StringComparison.Ordinal))
            {
                matched = true;
                break;
            }
            if (path == p)
            {
                matched = true;
                break;
            }
        }

        var contentType = ctx.Request.ContentType ?? "";
        if (matched && contentType.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
            ctx.Request.ContentLength is > 0)
        {
            ctx.Request.EnableBuffering();
            using var reader = new StreamReader(ctx.Request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            ctx.Request.Body.Position = 0;
            if (body.Length > 0)
            {
                var escaped = body.Replace("<", "&lt;").Replace(">", "&gt;");
                var bytes = Encoding.UTF8.GetBytes(escaped);
                ctx.Request.Body = new MemoryStream(bytes);
                ctx.Request.ContentLength = bytes.Length;
            }
        }

        await _next(ctx);
    }
}
