// 用户管理 CRUD 仓储（对应 Go 版 app/Repositories/System/user_repository.go 的 CRUD 部分）。
namespace RuoYi.Repositories;

using System.Text;
using Dapper;
using MySqlConnector;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class UserRepository
{
    private sealed class UserListRow
    {
        public long UserId { get; set; }
        public long? DeptId { get; set; }
        public string? NickName { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? Avatar { get; set; }
        public string? Phonenumber { get; set; }
        public string? Sex { get; set; }
        public string? Status { get; set; }
        public string? DelFlag { get; set; }
        public string? LoginIp { get; set; }
        public DateTime? LoginDate { get; set; }
        public string? CreateBy { get; set; }
        public DateTime? CreateTime { get; set; }
        public string? Remark { get; set; }
        public string? DeptName { get; set; }
        public string? Leader { get; set; }
    }

    private static SysUser ToUser(UserListRow row)
    {
        var user = new SysUser
        {
            UserId = row.UserId,
            DeptId = row.DeptId,
            UserName = row.UserName ?? "",
            NickName = row.NickName,
            Email = row.Email,
            Avatar = row.Avatar,
            Phonenumber = row.Phonenumber,
            Sex = row.Sex,
            Status = row.Status,
            DelFlag = row.DelFlag,
            LoginIp = row.LoginIp,
            LoginDate = row.LoginDate,
            CreateBy = row.CreateBy,
            CreateTime = row.CreateTime,
            Remark = row.Remark
        };
        if (row.DeptId is not null)
        {
            user.Dept = new SysDept
            {
                DeptId = row.DeptId.Value,
                DeptName = row.DeptName ?? "",
                Leader = row.Leader
            };
        }
        return user;
    }

    private static string ParamValue(SysUser q, string key)
    {
        if (q.Params is null || !q.Params.TryGetValue(key, out var v) || v is null) return "";
        return v.ToString() ?? "";
    }

    /// <summary>根据条件分页查询用户列表（对应 selectUserList；pd 为 null 时不分页）。</summary>
    public static async Task<(List<SysUser> List, long Total)> SelectUserListAsync(SysUser q, string dataScope,
        PageDomain? pd)
    {
        var sql = new StringBuilder("""
            select u.user_id, u.dept_id, u.nick_name, u.user_name, u.email, u.avatar, u.phonenumber, u.sex, u.status,
                   u.del_flag, u.login_ip, u.login_date, u.create_by, u.create_time, u.remark, d.dept_name, d.leader
            from sys_user u
            left join sys_dept d on u.dept_id = d.dept_id
            where u.del_flag = '0'
            """);
        var args = new DynamicParameters();
        if (q.UserId != 0)
        {
            sql.Append(" and u.user_id = @userId");
            args.Add("userId", q.UserId);
        }
        if (!string.IsNullOrEmpty(q.UserName))
        {
            sql.Append(" and u.user_name like concat('%', @userName, '%')");
            args.Add("userName", q.UserName);
        }
        if (!string.IsNullOrEmpty(q.Status))
        {
            sql.Append(" and u.status = @status");
            args.Add("status", q.Status);
        }
        if (!string.IsNullOrEmpty(q.Phonenumber))
        {
            sql.Append(" and u.phonenumber like concat('%', @phonenumber, '%')");
            args.Add("phonenumber", q.Phonenumber);
        }
        var beginTime = ParamValue(q, "beginTime");
        if (beginTime.Length > 0)
        {
            sql.Append(" and date_format(u.create_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')");
            args.Add("beginTime", beginTime);
        }
        var endTime = ParamValue(q, "endTime");
        if (endTime.Length > 0)
        {
            sql.Append(" and date_format(u.create_time,'%Y%m%d') <= date_format(@endTime,'%Y%m%d')");
            args.Add("endTime", endTime);
        }
        if (q.DeptId is not null && q.DeptId.Value != 0)
        {
            sql.Append(
                " and (u.dept_id = @deptId or u.dept_id in ( select t.dept_id from sys_dept t where find_in_set(@deptId, ancestors) ))");
            args.Add("deptId", q.DeptId.Value);
        }
        sql.Append(dataScope);

        var baseSql = sql.ToString();
        if (pd is null)
        {
            var rows = await Db.QueryAsync<UserListRow>(baseSql, args);
            return (rows.Select(ToUser).ToList(), 0);
        }

        var total = await Db.ScalarLongAsync("select count(*) from (" + baseSql + ") _page_count_", args);
        var listSql = baseSql;
        var order = pd.OrderBy();
        if (order.Length > 0) listSql += " order by " + order;
        if (pd.HasPage)
        {
            listSql += " limit @limit offset @offset";
            args.Add("limit", pd.Limit());
            args.Add("offset", pd.Offset());
        }
        var listRows = await Db.QueryAsync<UserListRow>(listSql, args);
        return (listRows.Select(ToUser).ToList(), total);
    }

    /// <summary>校验用户名称是否唯一（对应 checkUserNameUnique）。</summary>
    public static Task<SysUser?> CheckUserNameUniqueAsync(string userName) =>
        Db.FirstAsync<SysUser>(
            "select user_id, user_name from sys_user where user_name = @userName and del_flag = '0' limit 1",
            new { userName });

    /// <summary>校验手机号码是否唯一（对应 checkPhoneUnique）。</summary>
    public static Task<SysUser?> CheckPhoneUniqueAsync(string phonenumber) =>
        Db.FirstAsync<SysUser>(
            "select user_id, phonenumber from sys_user where phonenumber = @phonenumber and del_flag = '0' limit 1",
            new { phonenumber });

    /// <summary>校验邮箱是否唯一（对应 checkEmailUnique）。</summary>
    public static Task<SysUser?> CheckEmailUniqueAsync(string email) =>
        Db.FirstAsync<SysUser>(
            "select user_id, email from sys_user where email = @email and del_flag = '0' limit 1", new { email });

    /// <summary>新增用户（对应 insertUser，动态列插入并回填自增主键）。</summary>
    public static async Task<int> InsertUserAsync(SysUser user)
    {
        await using var conn = Db.Open();
        return await InsertUserInternalAsync(conn, null, user);
    }

    private static async Task<int> InsertUserInternalAsync(MySqlConnection conn, MySqlTransaction? tx, SysUser user)
    {
        var cols = new List<string>();
        var vals = new List<string>();
        var args = new DynamicParameters();
        if (user.UserId != 0)
        {
            cols.Add("user_id");
            vals.Add("@UserId");
            args.Add("UserId", user.UserId);
        }
        if (user.DeptId is not null && user.DeptId.Value != 0)
        {
            cols.Add("dept_id");
            vals.Add("@DeptId");
            args.Add("DeptId", user.DeptId.Value);
        }
        if (!string.IsNullOrEmpty(user.UserName))
        {
            cols.Add("user_name");
            vals.Add("@UserName");
            args.Add("UserName", user.UserName);
        }
        if (!string.IsNullOrEmpty(user.NickName))
        {
            cols.Add("nick_name");
            vals.Add("@NickName");
            args.Add("NickName", user.NickName);
        }
        if (!string.IsNullOrEmpty(user.Email))
        {
            cols.Add("email");
            vals.Add("@Email");
            args.Add("Email", user.Email);
        }
        if (!string.IsNullOrEmpty(user.Avatar))
        {
            cols.Add("avatar");
            vals.Add("@Avatar");
            args.Add("Avatar", user.Avatar);
        }
        if (!string.IsNullOrEmpty(user.Phonenumber))
        {
            cols.Add("phonenumber");
            vals.Add("@Phonenumber");
            args.Add("Phonenumber", user.Phonenumber);
        }
        if (!string.IsNullOrEmpty(user.Sex))
        {
            cols.Add("sex");
            vals.Add("@Sex");
            args.Add("Sex", user.Sex);
        }
        if (!string.IsNullOrEmpty(user.Password))
        {
            cols.Add("password");
            vals.Add("@Password");
            args.Add("Password", user.Password);
        }
        if (!string.IsNullOrEmpty(user.Status))
        {
            cols.Add("status");
            vals.Add("@Status");
            args.Add("Status", user.Status);
        }
        if (user.PwdUpdateDate is not null)
        {
            cols.Add("pwd_update_date");
            vals.Add("@PwdUpdateDate");
            args.Add("PwdUpdateDate", user.PwdUpdateDate);
        }
        if (!string.IsNullOrEmpty(user.CreateBy))
        {
            cols.Add("create_by");
            vals.Add("@CreateBy");
            args.Add("CreateBy", user.CreateBy);
        }
        if (!string.IsNullOrEmpty(user.Remark))
        {
            cols.Add("remark");
            vals.Add("@Remark");
            args.Add("Remark", user.Remark);
        }
        cols.Add("create_time");
        vals.Add("sysdate()");

        var sql = "insert into sys_user(" + string.Join(", ", cols) + ") values (" + string.Join(", ", vals) + ")";
        await conn.ExecuteAsync(sql, args, tx);
        user.UserId = await conn.ExecuteScalarAsync<long?>("select last_insert_id()", null, tx) ?? 0;
        return 1;
    }

    /// <summary>修改用户（对应 updateUser，动态 set）。</summary>
    public static async Task<int> UpdateUserAsync(SysUser user)
    {
        await using var conn = Db.Open();
        return await UpdateUserInternalAsync(conn, null, user);
    }

    private static async Task<int> UpdateUserInternalAsync(MySqlConnection conn, MySqlTransaction? tx, SysUser user)
    {
        var sets = new List<string>();
        var args = new DynamicParameters();
        if (user.DeptId is not null && user.DeptId.Value != 0)
        {
            sets.Add("dept_id = @DeptId");
            args.Add("DeptId", user.DeptId.Value);
        }
        if (!string.IsNullOrEmpty(user.NickName))
        {
            sets.Add("nick_name = @NickName");
            args.Add("NickName", user.NickName);
        }
        if (!string.IsNullOrEmpty(user.Email))
        {
            sets.Add("email = @Email");
            args.Add("Email", user.Email);
        }
        if (!string.IsNullOrEmpty(user.Phonenumber))
        {
            sets.Add("phonenumber = @Phonenumber");
            args.Add("Phonenumber", user.Phonenumber);
        }
        if (!string.IsNullOrEmpty(user.Sex))
        {
            sets.Add("sex = @Sex");
            args.Add("Sex", user.Sex);
        }
        if (!string.IsNullOrEmpty(user.Avatar))
        {
            sets.Add("avatar = @Avatar");
            args.Add("Avatar", user.Avatar);
        }
        if (!string.IsNullOrEmpty(user.Password))
        {
            sets.Add("password = @Password");
            args.Add("Password", user.Password);
        }
        if (!string.IsNullOrEmpty(user.Status))
        {
            sets.Add("status = @Status");
            args.Add("Status", user.Status);
        }
        if (!string.IsNullOrEmpty(user.LoginIp))
        {
            sets.Add("login_ip = @LoginIp");
            args.Add("LoginIp", user.LoginIp);
        }
        if (user.LoginDate is not null)
        {
            sets.Add("login_date = @LoginDate");
            args.Add("LoginDate", user.LoginDate);
        }
        if (!string.IsNullOrEmpty(user.UpdateBy))
        {
            sets.Add("update_by = @UpdateBy");
            args.Add("UpdateBy", user.UpdateBy);
        }
        if (!string.IsNullOrEmpty(user.Remark))
        {
            sets.Add("remark = @Remark");
            args.Add("Remark", user.Remark);
        }
        if (sets.Count == 0) return 0;
        sets.Add("update_time = sysdate()");
        args.Add("UserId", user.UserId);
        var sql = "update sys_user set " + string.Join(", ", sets) + " where user_id = @UserId";
        return await conn.ExecuteAsync(sql, args, tx);
    }

    /// <summary>修改用户状态（对应 updateUserStatus）。</summary>
    public static Task<int> UpdateUserStatusAsync(long userId, string? status) =>
        Db.ExecuteAsync("update sys_user set status = @status, update_time = sysdate() where user_id = @userId",
            new { status, userId });

    /// <summary>重置用户密码（对应 resetUserPwd）。</summary>
    public static Task<int> ResetUserPwdAsync(long userId, string password) =>
        Db.ExecuteAsync(
            "update sys_user set pwd_update_date = sysdate(), password = @password, update_time = sysdate() where user_id = @userId",
            new { password, userId });

    // ---------------- 事务组合操作（对应 Service 层事务内的多表写入） ----------------

    /// <summary>新增用户 + 岗位/角色关联（对应 insertUser 事务）。</summary>
    public static async Task<int> InsertUserWithRelationsAsync(SysUser user)
    {
        await using var conn = Db.Open();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            var rows = await InsertUserInternalAsync(conn, tx, user);
            await BatchUserPostInternalAsync(conn, tx, user.UserId, user.PostIds);
            await BatchUserRoleInternalAsync(conn, tx, user.UserId, user.RoleIds);
            await tx.CommitAsync();
            return rows;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>修改用户 + 角色/岗位关联（对应 updateUser 事务）。</summary>
    public static async Task<int> UpdateUserWithRelationsAsync(SysUser user)
    {
        await using var conn = Db.Open();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await conn.ExecuteAsync("delete from sys_user_role where user_id = @userId",
                new { userId = user.UserId }, tx);
            await BatchUserRoleInternalAsync(conn, tx, user.UserId, user.RoleIds);
            await conn.ExecuteAsync("delete from sys_user_post where user_id = @userId",
                new { userId = user.UserId }, tx);
            await BatchUserPostInternalAsync(conn, tx, user.UserId, user.PostIds);
            var rows = await UpdateUserInternalAsync(conn, tx, user);
            await tx.CommitAsync();
            return rows;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>用户授权角色（对应 insertUserAuth 事务）。</summary>
    public static async Task<int> InsertUserAuthAsync(long userId, List<long>? roleIds)
    {
        await using var conn = Db.Open();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await conn.ExecuteAsync("delete from sys_user_role where user_id = @userId", new { userId }, tx);
            await BatchUserRoleInternalAsync(conn, tx, userId, roleIds);
            await tx.CommitAsync();
            return 1;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    /// <summary>批量删除用户（逻辑删除 + 清理关联，对应 deleteUserByIds 事务）。</summary>
    public static async Task<int> DeleteUserByIdsWithRelationsAsync(List<long> userIds)
    {
        if (userIds.Count == 0) return 0;
        var args = new DynamicParameters();
        var placeholders = new List<string>();
        for (var i = 0; i < userIds.Count; i++)
        {
            placeholders.Add("@id" + i);
            args.Add("id" + i, userIds[i]);
        }
        var inClause = string.Join(", ", placeholders);

        await using var conn = Db.Open();
        await using var tx = await conn.BeginTransactionAsync();
        try
        {
            await conn.ExecuteAsync("delete from sys_user_role where user_id in (" + inClause + ")", args, tx);
            await conn.ExecuteAsync("delete from sys_user_post where user_id in (" + inClause + ")", args, tx);
            var rows = await conn.ExecuteAsync(
                "update sys_user set del_flag = '2' where user_id in (" + inClause + ")", args, tx);
            await tx.CommitAsync();
            return rows;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task BatchUserRoleInternalAsync(MySqlConnection conn, MySqlTransaction? tx, long userId,
        List<long>? roleIds)
    {
        if (roleIds is null || roleIds.Count == 0) return;
        var args = new DynamicParameters();
        var values = new List<string>();
        for (var i = 0; i < roleIds.Count; i++)
        {
            values.Add($"(@userId, @roleId{i})");
            args.Add("roleId" + i, roleIds[i]);
        }
        args.Add("userId", userId);
        await conn.ExecuteAsync("insert into sys_user_role(user_id, role_id) values " + string.Join(", ", values),
            args, tx);
    }

    private static async Task BatchUserPostInternalAsync(MySqlConnection conn, MySqlTransaction? tx, long userId,
        List<long>? postIds)
    {
        if (postIds is null || postIds.Count == 0) return;
        var args = new DynamicParameters();
        var values = new List<string>();
        for (var i = 0; i < postIds.Count; i++)
        {
            values.Add($"(@userId, @postId{i})");
            args.Add("postId" + i, postIds[i]);
        }
        args.Add("userId", userId);
        await conn.ExecuteAsync("insert into sys_user_post(user_id, post_id) values " + string.Join(", ", values),
            args, tx);
    }
}
