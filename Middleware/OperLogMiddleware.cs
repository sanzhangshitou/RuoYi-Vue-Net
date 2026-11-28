// 操作日志与防重复提交中间件（对应 Java @Log + LogAspect / @RepeatSubmit，Go 版同名中间件）。
namespace RuoYi.Middleware;

using System.Diagnostics;
using System.Text;
using System.Text.Json;
using RuoYi.Attributes;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

public sealed class OperLogMiddleware
{
    private readonly RequestDelegate _next;

    private static readonly string[] ExcludeProperties =
        { "password", "oldPassword", "newPassword", "confirmPassword" };

    private const int ParamMaxLength = 2000;

    public OperLogMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var attr = ctx.GetEndpoint()?.Metadata.GetMetadata<OperLogAttribute>();
        if (attr is null)
        {
            await _next(ctx);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var operParam = await ReadParamAsync(ctx);
        var state = new OperLogState(attr, operParam, stopwatch);
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            Save(ctx, state, 1, ex.Message);
            throw;
        }
        Save(ctx, state, 0, null);
    }

    private sealed class OperLogState
    {
        public OperLogAttribute Attr { get; }
        public string Param { get; }
        public Stopwatch Stopwatch { get; }
        public DateTime StartTime { get; } = DateTime.Now;

        public OperLogState(OperLogAttribute attr, string param, Stopwatch stopwatch)
        {
            Attr = attr;
            Param = param;
            Stopwatch = stopwatch;
        }
    }

    private static async Task<string> ReadParamAsync(HttpContext ctx)
    {
        if (ctx.Request.ContentLength is > 0 and < ParamMaxLength)
        {
            ctx.Request.EnableBuffering();
            using var reader = new StreamReader(ctx.Request.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            ctx.Request.Body.Position = 0;
            return MaskSensitive(body);
        }
        if (HttpMethods.IsGet(ctx.Request.Method))
        {
            return ctx.Request.QueryString.HasValue ? ctx.Request.QueryString.Value! : "";
        }
        return "";
    }

    private static string MaskSensitive(string body)
    {
        if (string.IsNullOrEmpty(body)) return body;
        try
        {
            var node = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(body);
            if (node is null) return Truncate(body);
            var dict = node.Where(kv => !ExcludeProperties.Contains(kv.Key))
                .ToDictionary(kv => kv.Key, kv => (object?)kv.Value);
            return Truncate(JsonSerializer.Serialize(dict));
        }
        catch
        {
            return Truncate(body);
        }
    }

    private static string Truncate(string s) => s.Length > ParamMaxLength ? s[..ParamMaxLength] : s;

    private static void Save(HttpContext ctx, OperLogState state, int status, string? errorMsg)
    {
        var loginUser = CurrentUser.Get(ctx);
        var route = (ctx.GetEndpoint() as Microsoft.AspNetCore.Routing.RouteEndpoint)?.RoutePattern.RawText;
        var log = new SysOperLog
        {
            Title = state.Attr.Title,
            BusinessType = state.Attr.BusinessType,
            Method = route ?? ctx.Request.Path.Value,
            RequestMethod = ctx.Request.Method,
            OperatorType = 1,
            OperName = loginUser?.User?.UserName,
            DeptName = loginUser?.User?.Dept?.DeptName,
            OperUrl = ctx.Request.Path + ctx.Request.QueryString,
            OperIp = HttpUtil.GetIpAddr(ctx),
            OperLocation = HttpUtil.RealAddressByIp(HttpUtil.GetIpAddr(ctx)),
            OperParam = state.Param,
            Status = status,
            ErrorMsg = errorMsg,
            OperTime = state.StartTime,
            CostTime = state.Stopwatch.ElapsedMilliseconds
        };
        _ = Task.Run(async () =>
        {
            try
            {
                await OperLogRepository.InsertOperlogAsync(log);
            }
            catch
            {
                // 异步失败不影响主流程
            }
        });
    }
}

/// <summary>防重复提交（对应 @RepeatSubmit + SameUrlDataInterceptor）。</summary>
public sealed class RepeatSubmitMiddleware
{
    private readonly RequestDelegate _next;

    public RepeatSubmitMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext ctx)
    {
        var attr = ctx.GetEndpoint()?.Metadata.GetMetadata<RepeatSubmitAttribute>();
        if (attr is null)
        {
            await _next(ctx);
            return;
        }

        var method = ctx.Request.Method;
        if (!HttpMethods.IsPost(method) && !HttpMethods.IsPut(method) && !HttpMethods.IsDelete(method))
        {
            await _next(ctx);
            return;
        }

        var body = "";
        if (ctx.Request.ContentLength is > 0)
        {
            ctx.Request.EnableBuffering();
            using var reader = new StreamReader(ctx.Request.Body, Encoding.UTF8, leaveOpen: true);
            body = await reader.ReadToEndAsync();
            ctx.Request.Body.Position = 0;
        }

        var key = Auth.TokenService.RepeatSubmitKey + method + ":" + ctx.Request.Path + ":" + body;
        if (Cache.Exists(key))
        {
            throw new BizException("不允许重复提交，请稍候再试");
        }
        Cache.SetString(key, "", Math.Max(attr.IntervalMs / 60000, 0) + 1);

        await _next(ctx);
    }
}
