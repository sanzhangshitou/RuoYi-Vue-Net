// 参数配置控制器（对应 Go 版 config_controller.go / Java 版 SysConfigController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class ConfigController : ControllerBase
{
    [HttpGet("/system/config/list")]
    [RequiresPermission("system:config:list")]
    public async Task<TableData> List([FromQuery] string? configName, [FromQuery] string? configType,
        [FromQuery] string? configKey)
    {
        var list = await ConfigService.SelectConfigListAsync(
            new SysConfig { ConfigName = configName ?? "", ConfigType = configType, ConfigKey = configKey ?? "" },
            Query("params[beginTime]"), Query("params[endTime]"));
        return TableData.Of(Slice(list, PageDomain.From(HttpContext)), list.Count);
    }

    [HttpPost("/system/config/export")]
    [RequiresPermission("system:config:export")]
    [OperLog("参数管理", BusinessTypes.Export)]
    public async Task<FileContentResult> Export()
    {
        var form = Request.HasFormContentType ? await Request.ReadFormAsync() : null;
        string Value(string key)
        {
            var v = Request.Query[key].ToString();
            return !string.IsNullOrEmpty(v) ? v : form?[key].ToString() ?? "";
        }

        var list = await ConfigService.SelectConfigListAsync(
            new SysConfig { ConfigName = Value("configName"), ConfigType = Value("configType"), ConfigKey = Value("configKey") },
            Value("params[beginTime]"), Value("params[endTime]"));
        return ExcelHelper.ExportFile(ConfigService.BuildConfigExportRows(list), "Sheet1", "参数数据");
    }

    /// <summary>根据参数键名查询参数值（对应 getConfigKey，值放 msg）。</summary>
    [HttpGet("/system/config/configKey/{configKey}")]
    public AjaxResult GetKey([FromRoute] string configKey) =>
        AjaxResult.SuccessMsgData(ConfigService.SelectConfigByKey(configKey), null);

    [HttpDelete("/system/config/refreshCache")]
    [RequiresPermission("system:config:remove")]
    [OperLog("参数管理", BusinessTypes.Clean)]
    public AjaxResult RefreshCache()
    {
        ConfigService.ResetConfigCache();
        return AjaxResult.Success();
    }

    [HttpGet("/system/config/{configId}")]
    [RequiresPermission("system:config:query")]
    public async Task<AjaxResult> Get([FromRoute] string configId) =>
        AjaxResult.SuccessData(await ConfigService.SelectConfigByIdAsync(ParseId(configId)));

    [HttpPost("/system/config")]
    [RequiresPermission("system:config:add")]
    [OperLog("参数管理", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysConfig? body)
    {
        if (body is null) throw new BizException("参数信息不完整");
        if (!await ConfigService.CheckConfigKeyUniqueAsync(body))
        {
            return AjaxResult.Error("新增参数'" + body.ConfigName + "'失败，参数键名已存在");
        }
        body.CreateBy = CurrentUser.Require(HttpContext).User?.UserName;
        await ConfigService.InsertConfigAsync(body);
        ConfigService.ClearConfigCache();
        return AjaxResult.Success();
    }

    [HttpPut("/system/config")]
    [RequiresPermission("system:config:edit")]
    [OperLog("参数管理", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Edit([FromBody] SysConfig? body)
    {
        if (body is null) throw new BizException("参数信息不完整");
        if (!await ConfigService.CheckConfigKeyUniqueAsync(body))
        {
            return AjaxResult.Error("修改参数'" + body.ConfigName + "'失败，参数键名已存在");
        }
        body.UpdateBy = CurrentUser.Require(HttpContext).User?.UserName;
        await ConfigService.UpdateConfigAsync(body);
        ConfigService.ClearConfigCache();
        return AjaxResult.Success();
    }

    [HttpDelete("/system/config/{configIds}")]
    [RequiresPermission("system:config:remove")]
    [OperLog("参数管理", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove([FromRoute] string configIds)
    {
        await ConfigService.DeleteConfigByIdsAsync(ParseIds(configIds));
        ConfigService.ClearConfigCache();
        return AjaxResult.Success();
    }

    // ---------------- 辅助 ----------------

    private string? Query(string key) => Request.Query[key].ToString();

    private static long ParseId(string? raw) => long.TryParse(raw, out var id) ? id : 0;

    private static List<long> ParseIds(string? raw) =>
        (raw ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => long.TryParse(p.Trim(), out var id) ? id : (long?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

    private static List<T> Slice<T>(List<T> list, PageDomain pd)
    {
        if (!pd.HasPage) return list;
        var start = Math.Min(pd.Offset(), list.Count);
        var end = Math.Min(start + pd.Limit(), list.Count);
        return list.GetRange(start, end - start);
    }
}
