// 异步日志（对应 Java 版 AsyncManager + AsyncFactory / Go 版 Services/Async）。
namespace RuoYi.Services;

using RuoYi.Common;
using RuoYi.Models;
using RuoYi.Repositories;

public static class AsyncLogger
{
    /// <summary>记录登录日志（异步，失败不影响主流程）。</summary>
    public static void RecordLogininfor(string username, string status, string message, string ip, string browser, string os)
    {
        var info = new SysLogininfor
        {
            UserName = username,
            Ipaddr = ip,
            LoginLocation = HttpUtil.RealAddressByIp(ip),
            Browser = browser,
            Os = os,
            Status = status == "Error" ? "1" : "0",
            Msg = message,
            LoginTime = DateTime.Now
        };
        _ = Task.Run(async () =>
        {
            try
            {
                await LogininforRepository.InsertLogininforAsync(info);
            }
            catch
            {
                // 异步失败不影响主流程（与 Java AsyncManager 一致）
            }
        });
    }

    /// <summary>记录退出日志。</summary>
    public static void LogoutRecord(string username, string ipaddr, string location, string browser, string osName)
    {
        var info = new SysLogininfor
        {
            UserName = username,
            Ipaddr = ipaddr,
            LoginLocation = location,
            Browser = browser,
            Os = osName,
            Status = "0",
            Msg = "退出成功",
            LoginTime = DateTime.Now
        };
        _ = Task.Run(async () =>
        {
            try
            {
                await LogininforRepository.InsertLogininforAsync(info);
            }
            catch
            {
                // ignore
            }
        });
    }
}
