// 岗位仓储（对应 Go 版 app/Repositories/System/post_repository.go）。
namespace RuoYi.Repositories;

using Dapper;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class PostRepository
{
    private const string SelectPostVo = """
        select post_id, post_code, post_name, post_sort, status, create_by, create_time, remark
        from sys_post
        """;

    /// <summary>查询岗位信息集合（对应 selectPostList）。</summary>
    public static async Task<(List<SysPost> Rows, long Total)> SelectPostListAsync(SysPost q, PageDomain? pd)
    {
        var sql = SelectPostVo + " where 1 = 1";
        var dp = new DynamicParameters();
        if (!string.IsNullOrEmpty(q.PostCode))
        {
            sql += " and post_code like concat('%', @postCode, '%')";
            dp.Add("postCode", q.PostCode);
        }
        if (!string.IsNullOrEmpty(q.Status))
        {
            sql += " and status = @status";
            dp.Add("status", q.Status);
        }
        if (!string.IsNullOrEmpty(q.PostName))
        {
            sql += " and post_name like concat('%', @postName, '%')";
            dp.Add("postName", q.PostName);
        }

        var total = pd is null ? 0 : await Db.ScalarLongAsync("select count(*) from (" + sql + ") _page_count_", dp);
        if (pd is not null && !string.IsNullOrEmpty(pd.OrderBy())) sql += " order by " + pd.OrderBy();
        if (pd is { HasPage: true })
        {
            sql += " limit @limit offset @offset";
            dp.Add("limit", pd.Limit());
            dp.Add("offset", pd.Offset());
        }
        var rows = await Db.QueryAsync<SysPost>(sql, dp);
        return (rows, total);
    }

    /// <summary>查询所有岗位（对应 selectPostAll）。</summary>
    public static Task<List<SysPost>> SelectPostAllAsync() => Db.QueryAsync<SysPost>(SelectPostVo);

    /// <summary>通过岗位ID查询岗位（对应 selectPostById）。</summary>
    public static Task<SysPost?> SelectPostByIdAsync(long postId) =>
        Db.FirstAsync<SysPost>(SelectPostVo + " where post_id = @postId", new { postId });

    /// <summary>校验岗位名称是否唯一（对应 checkPostNameUnique）。</summary>
    public static Task<SysPost?> CheckPostNameUniqueAsync(string postName) =>
        Db.FirstAsync<SysPost>(SelectPostVo + " where post_name = @postName limit 1", new { postName });

    /// <summary>校验岗位编码是否唯一（对应 checkPostCodeUnique）。</summary>
    public static Task<SysPost?> CheckPostCodeUniqueAsync(string postCode) =>
        Db.FirstAsync<SysPost>(SelectPostVo + " where post_code = @postCode limit 1", new { postCode });

    /// <summary>通过岗位ID查询岗位使用数量（对应 countUserPostById）。</summary>
    public static Task<long> CountUserPostByIdAsync(long postId) =>
        Db.ScalarLongAsync("select count(1) from sys_user_post where post_id = @postId", new { postId });

    /// <summary>新增岗位（对应 insertPost，动态列插入）。</summary>
    public static Task<int> InsertPostAsync(SysPost post)
    {
        var cols = new List<string>();
        var vals = new List<string>();
        var dp = new DynamicParameters();
        if (post.PostId != 0)
        {
            cols.Add("post_id");
            vals.Add("@PostId");
            dp.Add("PostId", post.PostId);
        }
        if (!string.IsNullOrEmpty(post.PostCode))
        {
            cols.Add("post_code");
            vals.Add("@PostCode");
            dp.Add("PostCode", post.PostCode);
        }
        if (!string.IsNullOrEmpty(post.PostName))
        {
            cols.Add("post_name");
            vals.Add("@PostName");
            dp.Add("PostName", post.PostName);
        }
        cols.Add("post_sort");
        vals.Add("@PostSort");
        dp.Add("PostSort", post.PostSort);
        if (!string.IsNullOrEmpty(post.Status))
        {
            cols.Add("status");
            vals.Add("@Status");
            dp.Add("Status", post.Status);
        }
        if (!string.IsNullOrEmpty(post.Remark))
        {
            cols.Add("remark");
            vals.Add("@Remark");
            dp.Add("Remark", post.Remark);
        }
        if (!string.IsNullOrEmpty(post.CreateBy))
        {
            cols.Add("create_by");
            vals.Add("@CreateBy");
            dp.Add("CreateBy", post.CreateBy);
        }
        cols.Add("create_time");
        vals.Add("sysdate()");

        var sql = "insert into sys_post(" + string.Join(", ", cols) + ") values (" + string.Join(", ", vals) + ")";
        return Db.ExecuteAsync(sql, dp);
    }

    /// <summary>修改岗位（对应 updatePost，动态 set）。</summary>
    public static Task<int> UpdatePostAsync(SysPost post)
    {
        var sets = new List<string>();
        var dp = new DynamicParameters();
        if (!string.IsNullOrEmpty(post.PostCode))
        {
            sets.Add("post_code = @PostCode");
            dp.Add("PostCode", post.PostCode);
        }
        if (!string.IsNullOrEmpty(post.PostName))
        {
            sets.Add("post_name = @PostName");
            dp.Add("PostName", post.PostName);
        }
        sets.Add("post_sort = @PostSort");
        dp.Add("PostSort", post.PostSort);
        if (!string.IsNullOrEmpty(post.Status))
        {
            sets.Add("status = @Status");
            dp.Add("Status", post.Status);
        }
        if (!string.IsNullOrEmpty(post.Remark))
        {
            sets.Add("remark = @Remark");
            dp.Add("Remark", post.Remark);
        }
        if (!string.IsNullOrEmpty(post.UpdateBy))
        {
            sets.Add("update_by = @UpdateBy");
            dp.Add("UpdateBy", post.UpdateBy);
        }
        sets.Add("update_time = sysdate()");
        dp.Add("PostId", post.PostId);
        return Db.ExecuteAsync("update sys_post set " + string.Join(", ", sets) + " where post_id = @PostId", dp);
    }

    /// <summary>通过岗位ID删除岗位（对应 deletePostById，物理删除）。</summary>
    public static Task<int> DeletePostByIdAsync(long postId) =>
        Db.ExecuteAsync("delete from sys_post where post_id = @postId", new { postId });

    /// <summary>批量删除岗位（对应 deletePostByIds，物理删除）。</summary>
    public static Task<int> DeletePostByIdsAsync(List<long> postIds)
    {
        if (postIds.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_post where post_id in @postIds", new { postIds });
    }
}
