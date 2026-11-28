// 登录日志仓储（对应 Go 版 app/Repositories/Monitor/logininfor_repository.go，
// 补充 SysLogininforMapper 的分页查询 / 批量删除 / 清空）。
namespace RuoYi.Repositories;

using System.Text;
using Dapper;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class LogininforRepository
{
    private const string SelectLogininforVo = """
        select info_id, user_name, ipaddr, login_location, browser, os, status, msg, login_time
        from sys_logininfor
        """;

    /// <summary>查询登录日志（pd 为 null 时不分页，用于导出）。</summary>
    public static async Task<(List<SysLogininfor> Rows, long Total)> SelectLogininforPageAsync(
        SysLogininfor q, string? beginTime, string? endTime, PageDomain? pd)
    {
        var where = new StringBuilder(" where 1 = 1");
        var args = new DynamicParameters();

        if (!string.IsNullOrEmpty(q.Ipaddr))
        {
            where.Append(" and ipaddr like @ipaddr");
            args.Add("ipaddr", "%" + q.Ipaddr + "%");
        }
        if (!string.IsNullOrEmpty(q.Status))
        {
            where.Append(" and status = @status");
            args.Add("status", q.Status);
        }
        if (!string.IsNullOrEmpty(q.UserName))
        {
            where.Append(" and user_name like @userName");
            args.Add("userName", "%" + q.UserName + "%");
        }
        if (!string.IsNullOrEmpty(beginTime))
        {
            where.Append(" and date_format(login_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')");
            args.Add("beginTime", beginTime);
        }
        if (!string.IsNullOrEmpty(endTime))
        {
            where.Append(" and date_format(login_time,'%Y%m%d') <= date_format(@endTime,'%Y%m%d')");
            args.Add("endTime", endTime);
        }

        var total = await Db.ScalarLongAsync("select count(1) from sys_logininfor" + where, args);

        var orderBy = "info_id desc";
        if (pd is not null && pd.OrderBy().Length > 0)
        {
            orderBy = pd.OrderBy();
        }

        var sql = SelectLogininforVo + where + " order by " + orderBy;
        if (pd is { HasPage: true })
        {
            sql += " limit @limit offset @offset";
            args.Add("limit", pd.Limit());
            args.Add("offset", pd.Offset());
        }

        var rows = await Db.QueryAsync<SysLogininfor>(sql, args);
        return (rows, total);
    }

    /// <summary>批量删除登录日志（返回受影响行数）。</summary>
    public static Task<int> DeleteLogininforByIdsAsync(IReadOnlyCollection<long> ids)
    {
        if (ids.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_logininfor where info_id in @ids", new { ids });
    }

    /// <summary>清空登录日志。</summary>
    public static Task<int> CleanLogininforAsync() =>
        Db.ExecuteAsync("delete from sys_logininfor where 1 = 1");
}
