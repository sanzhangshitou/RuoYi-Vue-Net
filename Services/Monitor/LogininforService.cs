// 登录日志业务（对应 Go 版 app/Services/Monitor/logininfor_service.go / Java 版 SysLogininforServiceImpl）。
namespace RuoYi.Services;

using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

/// <summary>登录日志导出视图（对应 Java SysLogininfor 的 @Excel 列）。</summary>
public sealed class LogininforExportRow
{
    [ExcelColumn("序号", 0)] public long InfoId { get; set; }
    [ExcelColumn("用户账号", 1)] public string UserName { get; set; } = "";
    [ExcelColumn("登录状态", 2)] public string Status { get; set; } = "";
    [ExcelColumn("登录地址", 3)] public string Ipaddr { get; set; } = "";
    [ExcelColumn("登录地点", 4)] public string LoginLocation { get; set; } = "";
    [ExcelColumn("浏览器", 5)] public string Browser { get; set; } = "";
    [ExcelColumn("操作系统", 6)] public string Os { get; set; } = "";
    [ExcelColumn("提示消息", 7)] public string Msg { get; set; } = "";
    [ExcelColumn("访问时间", 8)] public DateTime? LoginTime { get; set; }
}

public static class LogininforService
{
    /// <summary>查询登录日志集合（pd 为 null 时查询全部，用于导出）。</summary>
    public static Task<(List<SysLogininfor> Rows, long Total)> SelectListAsync(
        SysLogininfor q, string? beginTime, string? endTime, PageDomain? pd) =>
        LogininforRepository.SelectLogininforPageAsync(q, beginTime, endTime, pd);

    /// <summary>查询导出数据（对应 ToExportVo）。</summary>
    public static async Task<List<LogininforExportRow>> SelectExportRowsAsync(
        SysLogininfor q, string? beginTime, string? endTime)
    {
        var (rows, _) = await LogininforRepository.SelectLogininforPageAsync(q, beginTime, endTime, null);
        return rows.Select(item => new LogininforExportRow
        {
            InfoId = item.InfoId,
            UserName = item.UserName ?? "",
            Status = StatusText(item.Status),
            Ipaddr = item.Ipaddr ?? "",
            LoginLocation = item.LoginLocation ?? "",
            Browser = item.Browser ?? "",
            Os = item.Os ?? "",
            Msg = item.Msg ?? "",
            LoginTime = item.LoginTime
        }).ToList();
    }

    /// <summary>批量删除登录日志（返回受影响行数）。</summary>
    public static Task<int> DeleteByIdsAsync(IReadOnlyCollection<long> ids) =>
        LogininforRepository.DeleteLogininforByIdsAsync(ids);

    /// <summary>清空登录日志。</summary>
    public static Task<int> CleanAsync() => LogininforRepository.CleanLogininforAsync();

    /// <summary>账户解锁：清除密码错误次数缓存 pwd_err_cnt:{userName}（对应 clearLoginRecordCache）。</summary>
    public static void Unlock(string userName)
    {
        var key = TokenService.PwdErrCntKey + userName;
        if (Cache.Exists(key)) Cache.Delete(key);
    }

    /// <summary>登录状态转换（0成功 1失败）。</summary>
    private static string StatusText(string? status) => status switch
    {
        "0" => "成功",
        "1" => "失败",
        _ => status ?? ""
    };
}
