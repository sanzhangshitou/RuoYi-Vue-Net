// 全局异常处理（对应 Java 版 GlobalExceptionHandler / Go 版 exception.Handler）。
namespace RuoYi.Middleware;

using RuoYi.Common;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (BizException ex)
        {
            await WriteAsync(ctx, ex.Code, ex.Message);
        }
        catch (BadHttpRequestException ex)
        {
            await WriteAsync(ctx, 500, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "请求异常 {Path}", ctx.Request.Path);
            await WriteAsync(ctx, 500, "系统异常，请联系管理员");
        }
    }

    private static async Task WriteAsync(HttpContext ctx, int code, string msg)
    {
        if (ctx.Response.HasStarted) return;
        ctx.Response.Clear();
        ctx.Response.StatusCode = StatusCodes.Status200OK;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        await ctx.Response.WriteAsJsonAsync(new AjaxResult { Code = code, Msg = msg });
    }
}

/// <summary>跨域（对应 Java ResourcesConfig.addCorsMappings / Go middleware.Cors）。</summary>
public sealed class CorsMiddleware
{
    private readonly RequestDelegate _next;

    public CorsMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var origin = ctx.Request.Headers.Origin.ToString();
        if (!string.IsNullOrEmpty(origin))
        {
            ctx.Response.Headers["Access-Control-Allow-Origin"] = origin;
            ctx.Response.Headers["Access-Control-Allow-Methods"] = "POST, GET, OPTIONS, DELETE, PUT";
            ctx.Response.Headers["Access-Control-Allow-Headers"] =
                "Content-Type, If-Match, If-Modified-Since, If-None-Match, If-Unmodified-Since, X-Requested-With, Authorization";
        }
        if (HttpMethods.IsOptions(ctx.Request.Method))
        {
            ctx.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }
        await _next(ctx);
    }
}
