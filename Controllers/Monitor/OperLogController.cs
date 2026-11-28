// 操作日志记录（对应 Go 版 operlog_controller.go / Java 版 SysOperlogController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class OperLogController : ControllerBase
{
    /// <summary>查询操作日志列表（GET /monitor/operlog/list）。</summary>
    [HttpGet("/monitor/operlog/list")]
    [RequiresPermission("monitor:operlog:list")]
    public async Task<TableData> List(
        [FromQuery] string? title,
        [FromQuery] string? operName,
        [FromQuery] int? businessType,
        [FromQuery] string? operIp,
        [FromQuery] string? status)
    {
        var q = BuildQuery(title, operName, businessType, operIp, status);
        var (beginTime, endTime) = TimeRange();
        var pd = PageDomain.From(HttpContext);
        var (rows, total) = await OperLogService.SelectListAsync(q, beginTime, endTime, pd);
        return TableData.Of(rows, total);
    }

    /// <summary>导出操作日志（POST /monitor/operlog/export）。</summary>
    [HttpPost("/monitor/operlog/export")]
    [RequiresPermission("monitor:operlog:export")]
    [OperLog("操作日志", BusinessTypes.Export)]
    public async Task<FileContentResult> Export()
    {
        var p = await RequestParamsAsync();
        var businessType = int.TryParse(p.GetValueOrDefault("businessType"), out var bt) ? bt : (int?)null;
        var q = BuildQuery(p.GetValueOrDefault("title"), p.GetValueOrDefault("operName"),
            businessType, p.GetValueOrDefault("operIp"), p.GetValueOrDefault("status"));
        var rows = await OperLogService.SelectExportRowsAsync(q,
            p.GetValueOrDefault("params[beginTime]"), p.GetValueOrDefault("params[endTime]"));
        return ExcelHelper.ExportFile(rows, "Sheet1", "操作日志");
    }

    /// <summary>删除操作日志（DELETE /monitor/operlog/{operIds}）。</summary>
    [HttpDelete("/monitor/operlog/{operIds}")]
    [RequiresPermission("monitor:operlog:remove")]
    [OperLog("操作日志", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove([FromRoute] string operIds)
    {
        var rows = await OperLogService.DeleteByIdsAsync(SplitInt64(operIds));
        return rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
    }

    /// <summary>清空操作日志（DELETE /monitor/operlog/clean）。</summary>
    [HttpDelete("/monitor/operlog/clean")]
    [RequiresPermission("monitor:operlog:remove")]
    [OperLog("操作日志", BusinessTypes.Clean)]
    public async Task<AjaxResult> Clean()
    {
        await OperLogService.CleanAsync();
        return AjaxResult.Success();
    }

    private static SysOperLog BuildQuery(
        string? title, string? operName, int? businessType, string? operIp, string? status) => new()
    {
        Title = title,
        OperName = operName,
        BusinessType = businessType ?? 0,
        OperIp = operIp,
        Status = int.TryParse(status, out var n) ? n : null
    };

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
