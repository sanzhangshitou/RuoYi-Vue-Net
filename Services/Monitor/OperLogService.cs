// 操作日志业务（对应 Go 版 app/Services/Monitor/operlog_service.go / Java 版 SysOperLogServiceImpl）。
namespace RuoYi.Services;

using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

/// <summary>操作日志导出视图（对应 Java SysOperLog 的 @Excel 列）。</summary>
public sealed class OperLogExportRow
{
    [ExcelColumn("操作序号", 0)] public long OperId { get; set; }
    [ExcelColumn("操作模块", 1)] public string Title { get; set; } = "";
    [ExcelColumn("业务类型", 2)] public string BusinessType { get; set; } = "";
    [ExcelColumn("请求方法", 3)] public string Method { get; set; } = "";
    [ExcelColumn("请求方式", 4)] public string RequestMethod { get; set; } = "";
    [ExcelColumn("操作类别", 5)] public string OperatorType { get; set; } = "";
    [ExcelColumn("操作人员", 6)] public string OperName { get; set; } = "";
    [ExcelColumn("部门名称", 7)] public string DeptName { get; set; } = "";
    [ExcelColumn("请求地址", 8)] public string OperUrl { get; set; } = "";
    [ExcelColumn("操作地址", 9)] public string OperIp { get; set; } = "";
    [ExcelColumn("操作地点", 10)] public string OperLocation { get; set; } = "";
    [ExcelColumn("请求参数", 11)] public string OperParam { get; set; } = "";
    [ExcelColumn("返回参数", 12)] public string JsonResult { get; set; } = "";
    [ExcelColumn("状态", 13)] public string Status { get; set; } = "";
    [ExcelColumn("错误消息", 14)] public string ErrorMsg { get; set; } = "";
    [ExcelColumn("操作时间", 15)] public DateTime? OperTime { get; set; }
    [ExcelColumn("消耗时间", 16)] public string CostTime { get; set; } = "";
}

public static class OperLogService
{
    /// <summary>查询操作日志集合（pd 为 null 时查询全部，用于导出）。</summary>
    public static Task<(List<SysOperLog> Rows, long Total)> SelectListAsync(
        SysOperLog q, string? beginTime, string? endTime, PageDomain? pd) =>
        OperLogRepository.SelectOperLogPageAsync(q, beginTime, endTime, pd);

    /// <summary>查询导出数据（对应 ToExportVo）。</summary>
    public static async Task<List<OperLogExportRow>> SelectExportRowsAsync(
        SysOperLog q, string? beginTime, string? endTime)
    {
        var (rows, _) = await OperLogRepository.SelectOperLogPageAsync(q, beginTime, endTime, null);
        return rows.Select(item => new OperLogExportRow
        {
            OperId = item.OperId,
            Title = item.Title ?? "",
            BusinessType = BusinessTypeText(item.BusinessType),
            Method = item.Method ?? "",
            RequestMethod = item.RequestMethod ?? "",
            OperatorType = OperatorTypeText(item.OperatorType),
            OperName = item.OperName ?? "",
            DeptName = item.DeptName ?? "",
            OperUrl = item.OperUrl ?? "",
            OperIp = item.OperIp ?? "",
            OperLocation = item.OperLocation ?? "",
            OperParam = item.OperParam ?? "",
            JsonResult = item.JsonResult ?? "",
            Status = StatusText(item.Status),
            ErrorMsg = item.ErrorMsg ?? "",
            OperTime = item.OperTime,
            CostTime = FormatCostTime(item.CostTime)
        }).ToList();
    }

    /// <summary>批量删除操作日志（返回受影响行数）。</summary>
    public static Task<int> DeleteByIdsAsync(IReadOnlyCollection<long> ids) =>
        OperLogRepository.DeleteOperLogByIdsAsync(ids);

    /// <summary>清空操作日志。</summary>
    public static Task<int> CleanAsync() => OperLogRepository.CleanOperLogAsync();

    /// <summary>业务类型转换（0=其它,1=新增,2=修改,3=删除,4=授权,5=导出,6=导入,7=强退,8=生成代码,9=清空数据）。</summary>
    private static string BusinessTypeText(int type) => type switch
    {
        0 => "其它",
        1 => "新增",
        2 => "修改",
        3 => "删除",
        4 => "授权",
        5 => "导出",
        6 => "导入",
        7 => "强退",
        8 => "生成代码",
        9 => "清空数据",
        _ => ""
    };

    /// <summary>操作类别转换（0=其它,1=后台用户,2=手机端用户）。</summary>
    private static string OperatorTypeText(int type) => type switch
    {
        0 => "其它",
        1 => "后台用户",
        2 => "手机端用户",
        _ => ""
    };

    /// <summary>操作状态转换（0=正常,1=异常）。</summary>
    private static string StatusText(int? status) => status switch
    {
        0 => "正常",
        1 => "异常",
        _ => ""
    };

    /// <summary>消耗时间拼接毫秒后缀（对应 @Excel(suffix = "毫秒")）。</summary>
    private static string FormatCostTime(long costTime) => costTime <= 0 ? "" : costTime + "毫秒";
}
