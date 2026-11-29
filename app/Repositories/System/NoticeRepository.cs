// 通知公告仓储（对应 Go 版 notice_repository.go / Java 版 SysNoticeMapper + SysNoticeReadMapper）。
namespace RuoYi.Repositories;

using Dapper;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static class NoticeRepository
{
    // notice_content 为 longblob，需转成字符串（对应 Java 版 longblob -> String 映射）
    private const string NoticeColumns =
        "notice_id, notice_title, notice_type, cast(notice_content as char) as notice_content, status, " +
        "create_by, create_time, update_by, update_time, remark";

    /// <summary>已读用户列表行（对应 resultType="java.util.Map" 的查询列）。</summary>
    public sealed class NoticeReadUserRow
    {
        public long UserId { get; set; }
        public string? UserName { get; set; }
        public string? NickName { get; set; }
        public string? DeptName { get; set; }
        public string? Phonenumber { get; set; }
        public DateTime? ReadTime { get; set; }
    }

    // ---------------- 公告 ----------------

    /// <summary>查询公告列表（对应 selectNoticeList）。</summary>
    public static async Task<List<SysNotice>> SelectNoticeListAsync(SysNotice q, string? beginTime, string? endTime)
    {
        var sql = "select " + NoticeColumns + " from sys_notice where 1=1";
        if (!string.IsNullOrEmpty(q.NoticeTitle)) sql += " and notice_title like concat('%', @noticeTitle, '%')";
        if (!string.IsNullOrEmpty(q.NoticeType)) sql += " and notice_type = @noticeType";
        if (!string.IsNullOrEmpty(q.CreateBy)) sql += " and create_by like concat('%', @createBy, '%')";
        if (!string.IsNullOrEmpty(beginTime)) sql += " and date_format(create_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')";
        if (!string.IsNullOrEmpty(endTime)) sql += " and date_format(create_time,'%Y%m%d') <= date_format(@endTime,'%Y%m%d')";
        sql += " order by notice_id desc";
        return await Db.QueryAsync<SysNotice>(sql,
            new { q.NoticeTitle, q.NoticeType, q.CreateBy, beginTime, endTime });
    }

    /// <summary>主键查询公告（对应 selectNoticeById）。</summary>
    public static Task<SysNotice?> SelectNoticeByIdAsync(long noticeId) =>
        Db.FirstAsync<SysNotice>(
            "select " + NoticeColumns + " from sys_notice where notice_id = @noticeId limit 1", new { noticeId });

    /// <summary>新增公告（对应 insertNotice）。</summary>
    public static async Task<int> InsertNoticeAsync(SysNotice n)
    {
        var rows = await Db.ExecuteAsync("""
            insert into sys_notice
                (notice_title, notice_type, notice_content, status, create_by, create_time, update_by, update_time, remark)
            values
                (@NoticeTitle, @NoticeType, @NoticeContent, @Status, @CreateBy, @CreateTime, @UpdateBy, @UpdateTime, @Remark)
            """, new
        {
            n.NoticeTitle,
            n.NoticeType,
            n.NoticeContent,
            n.Status,
            n.CreateBy,
            n.CreateTime,
            n.UpdateBy,
            n.UpdateTime,
            n.Remark
        });
        if (rows > 0) n.NoticeId = await Db.ScalarLongAsync("select last_insert_id()");
        return rows;
    }

    /// <summary>修改公告（对应 updateNotice：动态列 + update_time=sysdate()，不改 remark）。</summary>
    public static async Task<int> UpdateNoticeAsync(SysNotice n)
    {
        var sets = new List<string>();
        var p = new DynamicParameters();
        p.Add("noticeId", n.NoticeId);
        if (!string.IsNullOrEmpty(n.NoticeTitle))
        {
            sets.Add("notice_title = @noticeTitle");
            p.Add("noticeTitle", n.NoticeTitle);
        }
        if (!string.IsNullOrEmpty(n.NoticeType))
        {
            sets.Add("notice_type = @noticeType");
            p.Add("noticeType", n.NoticeType);
        }
        if (n.NoticeContent is not null)
        {
            sets.Add("notice_content = @noticeContent");
            p.Add("noticeContent", n.NoticeContent);
        }
        if (!string.IsNullOrEmpty(n.Status))
        {
            sets.Add("status = @status");
            p.Add("status", n.Status);
        }
        if (!string.IsNullOrEmpty(n.UpdateBy))
        {
            sets.Add("update_by = @updateBy");
            p.Add("updateBy", n.UpdateBy);
        }
        sets.Add("update_time = sysdate()");

        return await Db.ExecuteAsync(
            "update sys_notice set " + string.Join(", ", sets) + " where notice_id = @noticeId", p);
    }

    /// <summary>批量删除公告（对应 deleteNoticeByIds）。</summary>
    public static Task<int> DeleteNoticeByIdsAsync(List<long> ids)
    {
        if (ids.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_notice where notice_id in @ids", new { ids });
    }

    // ---------------- 公告已读 ----------------

    /// <summary>标记已读（对应 insertNoticeRead：insert ignore）。</summary>
    public static Task<int> InsertNoticeReadAsync(long noticeId, long userId) =>
        Db.ExecuteAsync(
            "insert ignore into sys_notice_read (notice_id, user_id, read_time) values (@noticeId, @userId, @readTime)",
            new { noticeId, userId, readTime = DateTime.Now });

    /// <summary>批量标记已读（对应 insertNoticeReadBatch）。</summary>
    public static Task<int> InsertNoticeReadBatchAsync(long userId, List<long> noticeIds)
    {
        if (noticeIds.Count == 0) return Task.FromResult(0);

        var p = new DynamicParameters();
        p.Add("userId", userId);
        p.Add("readTime", DateTime.Now);
        var values = new List<string>(noticeIds.Count);
        for (var i = 0; i < noticeIds.Count; i++)
        {
            p.Add("n" + i, noticeIds[i]);
            values.Add($"(@n{i}, @userId, @readTime)");
        }
        return Db.ExecuteAsync(
            "insert ignore into sys_notice_read (notice_id, user_id, read_time) values " + string.Join(", ", values),
            p);
    }

    /// <summary>查询某用户未读公告数量（对应 selectUnreadCount）。</summary>
    public static Task<long> SelectUnreadCountAsync(long userId) =>
        Db.ScalarLongAsync("""
            select count(*) from sys_notice n
            where n.status = '0' and not exists (
                select 1 from sys_notice_read r where r.notice_id = n.notice_id and r.user_id = @userId)
            """, new { userId });

    /// <summary>查询公告列表并标记当前用户已读状态（对应 selectNoticeListWithReadStatus）。</summary>
    public static Task<List<SysNotice>> SelectNoticeListWithReadStatusAsync(long userId, int limit) =>
        Db.QueryAsync<SysNotice>("""
            select n.notice_id, n.notice_title, n.notice_type, n.status, n.create_by, n.create_time,
                   case when r.notice_id is not null then 1 else 0 end as is_read
            from sys_notice n
            left join sys_notice_read r on r.notice_id = n.notice_id and r.user_id = @userId
            where n.status = '0'
            order by n.notice_id desc
            limit @limit
            """, new { userId, limit });

    /// <summary>查询已阅读某公告的用户列表（对应 selectReadUsersByNoticeId）。</summary>
    public static async Task<List<NoticeReadUserRow>> SelectReadUsersByNoticeIdAsync(long noticeId, string? searchValue)
    {
        var sql = """
            select u.user_id as userId, u.user_name as userName, u.nick_name as nickName,
                   d.dept_name as deptName, u.phonenumber as phonenumber, r.read_time as readTime
            from sys_notice_read r
            inner join sys_user u on u.user_id = r.user_id and u.del_flag = '0'
            left join sys_dept d on d.dept_id = u.dept_id
            where r.notice_id = @noticeId
            """;
        if (!string.IsNullOrEmpty(searchValue))
        {
            sql += " and (u.user_name like concat('%', @searchValue, '%') or u.nick_name like concat('%', @searchValue, '%'))";
        }
        sql += " order by r.read_time desc";
        return await Db.QueryAsync<NoticeReadUserRow>(sql, new { noticeId, searchValue });
    }

    /// <summary>删除公告时清理已读记录（对应 deleteByNoticeIds）。</summary>
    public static Task<int> DeleteByNoticeIdsAsync(List<long> noticeIds)
    {
        if (noticeIds.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_notice_read where notice_id in @ids", new { ids = noticeIds });
    }
}
