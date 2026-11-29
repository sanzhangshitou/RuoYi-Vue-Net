// 登录日志 / 操作日志仓储（对应 Go 版 Repositories/System、Repositories/Monitor）。
namespace RuoYi.Repositories;

using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class LogininforRepository
{
    public static Task<int> InsertLogininforAsync(SysLogininfor info) =>
        Db.ExecuteAsync("""
            insert into sys_logininfor (user_name, ipaddr, login_location, browser, os, status, msg, login_time)
            values (@UserName, @Ipaddr, @LoginLocation, @Browser, @Os, @Status, @Msg, @LoginTime)
            """, info);
}

public static partial class OperLogRepository
{
    public static Task<int> InsertOperlogAsync(SysOperLog log) =>
        Db.ExecuteAsync("""
            insert into sys_oper_log (title, business_type, method, request_method, operator_type, oper_name, dept_name,
                                      oper_url, oper_ip, oper_location, oper_param, json_result, status, error_msg, oper_time, cost_time)
            values (@Title, @BusinessType, @Method, @RequestMethod, @OperatorType, @OperName, @DeptName,
                    @OperUrl, @OperIp, @OperLocation, @OperParam, @JsonResult, @Status, @ErrorMsg, @OperTime, @CostTime)
            """, log);
}
