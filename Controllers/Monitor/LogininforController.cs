// 系统访问记录（对应 Go 版 logininfor_controller.go / Java 版 SysLogininforController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class LogininforController : ControllerBase
{
    /// <summary>查询登录日志列表（GET /monitor/logininfor/list）。</summary>
    [HttpGet("/monitor/logininfor/list")]
    [RequiresPermission("monitor:logininfor:list")]
    public async Task<TableData> List(
        [FromQuery] string? ipaddr,
        [FromQuery] string? userName,
        [FromQuery] string? status)
    {
        var q = new SysLogininfor { Ipaddr = ipaddr, UserName = userName, Status = status };
        var (beginTime, endTime) = TimeRange();
        var pd = PageDomain.From(HttpContext);
        var (rows, total) = await LogininforService.SelectListAsync(q, beginTime, endTime, pd);
        return TableData.Of(rows, total);
    }

    /// <summary>导出登录日志（POST /monitor/logininfor/export）。</summary>
    [HttpPost("/monitor/logininfor/export")]
    [RequiresPermission("monitor:logininfor:export")]
    [OperLog("登录日志", BusinessTypes.Export)]
    public async Task<FileContentResult> Export()
    {
        var p = await RequestParamsAsync();
        var q = new SysLogininfor
        {
            Ipaddr = p.GetValueOrDefault("ipaddr"),
            UserName = p.GetValueOrDefault("userName"),
            Status = p.GetValueOrDefault("status")
        };
        var rows = await LogininforService.SelectExportRowsAsync(q,
            p.GetValueOrDefault("params[beginTime]"), p.GetValueOrDefault("params[endTime]"));
        return ExcelHelper.ExportFile(rows, "Sheet1", "登录日志");
    }

    /// <summary>删除登录日志（DELETE /monitor/logininfor/{infoIds}）。</summary>
    [HttpDelete("/monitor/logininfor/{infoIds}")]
    [RequiresPermission("monitor:logininfor:remove")]
    [OperLog("登录日志", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove([FromRoute] string infoIds)
    {
        var rows = await LogininforService.DeleteByIdsAsync(SplitInt64(infoIds));
        return rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
    }

    /// <summary>清空登录日志（DELETE /monitor/logininfor/clean）。</summary>
    [HttpDelete("/monitor/logininfor/clean")]
    [RequiresPermission("monitor:logininfor:remove")]
    [OperLog("登录日志", BusinessTypes.Clean)]
    public async Task<AjaxResult> Clean()
    {
        await LogininforService.CleanAsync();
        return AjaxResult.Success();
    }

    /// <summary>账户解锁（GET /monitor/logininfor/unlock/{userName}）。</summary>
    [HttpGet("/monitor/logininfor/unlock/{userName}")]
    [RequiresPermission("monitor:logininfor:unlock")]
    [OperLog("账户解锁", BusinessTypes.Other)]
    public AjaxResult Unlock([FromRoute] string userName)
    {
        LogininforService.Unlock(userName);
        return AjaxResult.Success();
    }

    private (string? Begin, string? End) TimeRange()
    {
        var begin = Request.Query["params[beginTime]"].ToString();
        var end = Request.Query["params[endTime]"].ToString();
        return (begin.Length == 0 ? null : begin, end.Length == 0 ? null : end);
    }

    /// <summary>导出参数：优先 query，其次表单体（前端 download 以 x-www-form-urlencoded 提交）。</summary>
    private async Task<Dictionary<string, string>> RequestParamsAsync()
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in Request.Query)
        {
            if (!string.IsNullOrEmpty(kv.Value)) dict[kv.Key] = kv.Value.ToString();
        }
        if (!HttpMethods.IsPost(Request.Method)) return dict;

        try
        {
            var form = await Request.ReadFormAsync();
            foreach (var kv in form)
            {
                if (!string.IsNullOrEmpty(kv.Value) && !dict.ContainsKey(kv.Key)) dict[kv.Key] = kv.Value.ToString();
            }
        }
        catch
        {
            // 非表单请求忽略
        }
        return dict;
    }

    private static List<long> SplitInt64(string? raw)
    {
        var ids = new List<long>();
        if (string.IsNullOrEmpty(raw)) return ids;
        foreach (var part in raw.Split(','))
        {
            if (long.TryParse(part.Trim(), out var id)) ids.Add(id);
        }
        return ids;
    }
}
