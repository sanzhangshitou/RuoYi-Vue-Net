// 字典控制器（对应 Go 版 dict_controller.go / Java 版 SysDictTypeController + SysDictDataController）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class DictController : ControllerBase
{
    // ---------------- 字典类型 /system/dict/type ----------------

    [HttpGet("/system/dict/type/list")]
    [RequiresPermission("system:dict:list")]
    public async Task<TableData> TypeList([FromQuery] string? dictName, [FromQuery] string? dictType,
        [FromQuery] string? status)
    {
        var list = await DictService.SelectDictTypeListAsync(
            new SysDictType { DictName = dictName ?? "", DictType = dictType ?? "", Status = status },
            Query("params[beginTime]"), Query("params[endTime]"));
        return TableData.Of(Slice(list, PageDomain.From(HttpContext)), list.Count);
    }

    [HttpPost("/system/dict/type/export")]
    [RequiresPermission("system:dict:export")]
    [OperLog("字典类型", BusinessTypes.Export)]
    public async Task<FileContentResult> TypeExport()
    {
        var form = Request.HasFormContentType ? await Request.ReadFormAsync() : null;
        string Value(string key)
        {
            var v = Request.Query[key].ToString();
            return !string.IsNullOrEmpty(v) ? v : form?[key].ToString() ?? "";
        }

        var list = await DictService.SelectDictTypeListAsync(
            new SysDictType { DictName = Value("dictName"), DictType = Value("dictType"), Status = Value("status") },
            Value("params[beginTime]"), Value("params[endTime]"));
        return ExcelHelper.ExportFile(DictService.BuildDictTypeExportRows(list), "Sheet1", "字典类型");
    }

    [HttpGet("/system/dict/type/optionselect")]
    public async Task<AjaxResult> TypeOptionSelect() =>
        AjaxResult.SuccessData(await DictService.SelectDictTypeAllAsync());

    [HttpDelete("/system/dict/type/refreshCache")]
    [RequiresPermission("system:dict:remove")]
    [OperLog("字典类型", BusinessTypes.Clean)]
    public async Task<AjaxResult> TypeRefreshCache()
    {
        await DictService.ResetDictCacheAsync();
        return AjaxResult.Success();
    }

    [HttpGet("/system/dict/type/{dictId}")]
    [RequiresPermission("system:dict:query")]
    public async Task<AjaxResult> TypeGet([FromRoute] string dictId) =>
        AjaxResult.SuccessData(await DictService.SelectDictTypeByIdAsync(ParseId(dictId)));

    [HttpPost("/system/dict/type")]
    [RequiresPermission("system:dict:add")]
    [OperLog("字典类型", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> TypeAdd([FromBody] SysDictType? body)
    {
        if (body is null) throw new BizException("字典信息不完整");
        if (!await DictService.CheckDictTypeUniqueAsync(body))
        {
            return AjaxResult.Error("新增字典'" + body.DictName + "'失败，字典类型已存在");
        }
        body.CreateBy = CurrentUser.Require(HttpContext).User?.UserName;
        return ToAjax(await DictService.InsertDictTypeAsync(body));
    }

    [HttpPut("/system/dict/type")]
    [RequiresPermission("system:dict:edit")]
    [OperLog("字典类型", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> TypeEdit([FromBody] SysDictType? body)
    {
        if (body is null) throw new BizException("字典信息不完整");
        if (!await DictService.CheckDictTypeUniqueAsync(body))
        {
            return AjaxResult.Error("修改字典'" + body.DictName + "'失败，字典类型已存在");
        }
        body.UpdateBy = CurrentUser.Require(HttpContext).User?.UserName;
        return ToAjax(await DictService.UpdateDictTypeAsync(body));
    }

    [HttpDelete("/system/dict/type/{dictIds}")]
    [RequiresPermission("system:dict:remove")]
    [OperLog("字典类型", BusinessTypes.Delete)]
    public async Task<AjaxResult> TypeRemove([FromRoute] string dictIds)
    {
        await DictService.DeleteDictTypeByIdsAsync(ParseIds(dictIds));
        return AjaxResult.Success();
    }

    // ---------------- 字典数据 /system/dict/data ----------------

    [HttpGet("/system/dict/data/list")]
    [RequiresPermission("system:dict:list")]
    public async Task<TableData> DataList([FromQuery] string? dictType, [FromQuery] string? dictLabel,
        [FromQuery] string? status)
    {
        var list = await DictService.SelectDictDataListAsync(
            new SysDictData { DictType = dictType ?? "", DictLabel = dictLabel ?? "", Status = status });
        return TableData.Of(Slice(list, PageDomain.From(HttpContext)), list.Count);
    }

    [HttpPost("/system/dict/data/export")]
    [RequiresPermission("system:dict:export")]
    [OperLog("字典数据", BusinessTypes.Export)]
    public async Task<FileContentResult> DataExport()
    {
        var form = Request.HasFormContentType ? await Request.ReadFormAsync() : null;
        string Value(string key)
        {
            var v = Request.Query[key].ToString();
            return !string.IsNullOrEmpty(v) ? v : form?[key].ToString() ?? "";
        }

        var list = await DictService.SelectDictDataListAsync(
            new SysDictData { DictType = Value("dictType"), DictLabel = Value("dictLabel"), Status = Value("status") });
        return ExcelHelper.ExportFile(DictService.BuildDictDataExportRows(list), "Sheet1", "字典数据");
    }

    [HttpGet("/system/dict/data/type/{dictType}")]
    public async Task<AjaxResult> DataByType([FromRoute] string dictType) =>
        AjaxResult.SuccessData(await DictService.SelectDictDataByTypeAsync(dictType));

    [HttpGet("/system/dict/data/{dictCode}")]
    [RequiresPermission("system:dict:query")]
    public async Task<AjaxResult> DataGet([FromRoute] string dictCode) =>
        AjaxResult.SuccessData(await DictService.SelectDictDataByIdAsync(ParseId(dictCode)));

    [HttpPost("/system/dict/data")]
    [RequiresPermission("system:dict:add")]
    [OperLog("字典数据", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> DataAdd([FromBody] SysDictData? body)
    {
        if (body is null) throw new BizException("字典数据不完整");
        body.CreateBy = CurrentUser.Require(HttpContext).User?.UserName;
        return ToAjax(await DictService.InsertDictDataAsync(body));
    }

    [HttpPut("/system/dict/data")]
    [RequiresPermission("system:dict:edit")]
    [OperLog("字典数据", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> DataEdit([FromBody] SysDictData? body)
    {
        if (body is null) throw new BizException("字典数据不完整");
        body.UpdateBy = CurrentUser.Require(HttpContext).User?.UserName;
        return ToAjax(await DictService.UpdateDictDataAsync(body));
    }

    [HttpDelete("/system/dict/data/{dictCodes}")]
    [RequiresPermission("system:dict:remove")]
    [OperLog("字典类型", BusinessTypes.Delete)]
    public async Task<AjaxResult> DataRemove([FromRoute] string dictCodes)
    {
        await DictService.DeleteDictDataByIdsAsync(ParseIds(dictCodes));
        return AjaxResult.Success();
    }

    // ---------------- 辅助 ----------------

    private string? Query(string key) => Request.Query[key].ToString();

    private static AjaxResult ToAjax(int rows) => rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");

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
