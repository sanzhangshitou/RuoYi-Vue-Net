// 操作日志仓储（对应 Go 版 app/Repositories/Monitor/operlog_repository.go，
// 补充 SysOperLogMapper 的分页查询 / 批量删除 / 清空）。
namespace RuoYi.Repositories;

using System.Text;
using Dapper;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class OperLogRepository
{
    private const string SelectOperLogVo = """
        select oper_id, title, business_type, method, request_method, operator_type, oper_name, dept_name,
               oper_url, oper_ip, oper_location, oper_param, json_result, status, error_msg, oper_time, cost_time
        from sys_oper_log
        """;

    /// <summary>查询操作日志（pd 为 null 时不分页，用于导出）。</summary>
    public static async Task<(List<SysOperLog> Rows, long Total)> SelectOperLogPageAsync(
        SysOperLog q, string? beginTime, string? endTime, PageDomain? pd)
    {
        var where = new StringBuilder(" where 1 = 1");
        var args = new DynamicParameters();

        if (!string.IsNullOrEmpty(q.OperIp))
        {
            where.Append(" and oper_ip like @operIp");
            args.Add("operIp", "%" + q.OperIp + "%");
        }
        if (!string.IsNullOrEmpty(q.Title))
        {
            where.Append(" and title like @title");
            args.Add("title", "%" + q.Title + "%");
        }
        if (q.BusinessType != 0)
        {
            where.Append(" and business_type = @businessType");
            args.Add("businessType", q.BusinessType);
        }
        if (q.Status is not null)
        {
            where.Append(" and status = @status");
            args.Add("status", q.Status);
        }
        if (!string.IsNullOrEmpty(q.OperName))
        {
            where.Append(" and oper_name like @operName");
            args.Add("operName", "%" + q.OperName + "%");
        }
        if (!string.IsNullOrEmpty(beginTime))
        {
            where.Append(" and date_format(oper_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')");
            args.Add("beginTime", beginTime);
        }
        if (!string.IsNullOrEmpty(endTime))
        {
            where.Append(" and date_format(oper_time,'%Y%m%d') <= date_format(@endTime,'%Y%m%d')");
            args.Add("endTime", endTime);
        }

        var total = await Db.ScalarLongAsync("select count(1) from sys_oper_log" + where, args);

        var orderBy = "oper_id desc";
        if (pd is not null && pd.OrderBy().Length > 0)
        {
            orderBy = pd.OrderBy();
        }

        var sql = SelectOperLogVo + where + " order by " + orderBy;
        if (pd is { HasPage: true })
        {
            sql += " limit @limit offset @offset";
            args.Add("limit", pd.Limit());
            args.Add("offset", pd.Offset());
        }

        var rows = await Db.QueryAsync<SysOperLog>(sql, args);
        return (rows, total);
    }

    /// <summary>批量删除操作日志（返回受影响行数）。</summary>
    public static Task<int> DeleteOperLogByIdsAsync(IReadOnlyCollection<long> ids)
    {
        if (ids.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_oper_log where oper_id in @ids", new { ids });
    }

    /// <summary>清空操作日志。</summary>
    public static Task<int> CleanOperLogAsync() =>
        Db.ExecuteAsync("delete from sys_oper_log where 1 = 1");
}
