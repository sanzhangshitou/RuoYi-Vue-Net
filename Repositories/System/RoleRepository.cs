// 角色仓储（对应 Go 版 app/Repositories/System/role_repository.go + 用户角色关联）。
namespace RuoYi.Repositories;

using Dapper;
using MySqlConnector;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class RoleRepository
{
    private const string SelectRoleVo = """
        select distinct r.role_id, r.role_name, r.role_key, r.role_sort, r.data_scope, r.menu_check_strictly, r.dept_check_strictly,
               r.status, r.del_flag, r.create_time, r.remark
        from sys_role r
        left join sys_user_role ur on ur.role_id = r.role_id
        left join sys_user u on u.user_id = ur.user_id
        left join sys_dept d on u.dept_id = d.dept_id
        """;

    private const string SelectAuthUserVo = """
        select distinct u.user_id, u.dept_id, u.user_name, u.nick_name, u.email, u.phonenumber, u.status, u.create_time
        from sys_user u
        left join sys_dept d on u.dept_id = d.dept_id
        left join sys_user_role ur on u.user_id = ur.user_id
        left join sys_role r on r.role_id = ur.role_id
        """;

    /// <summary>事务包装（对应 Go 版 db.Transaction）。</summary>
    private static async Task<T> TransactionAsync<T>(Func<MySqlConnection, MySqlTransaction, Task<T>> action)
    {
        using var conn = Db.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            var result = await action(conn, tx);
            tx.Commit();
            return result;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>根据条件分页查询角色列表（对应 selectRoleList）。</summary>
    public static async Task<(List<SysRole> Rows, long Total)> SelectRoleListAsync(
        SysRole q, string dataScope, PageDomain? pd)
    {
        var sql = SelectRoleVo + " where r.del_flag = '0'";
        var dp = new DynamicParameters();
        if (q.RoleId != 0)
        {
            sql += " and r.role_id = @roleId";
            dp.Add("roleId", q.RoleId);
        }
        if (!string.IsNullOrEmpty(q.RoleName))
        {
            sql += " and r.role_name like concat('%', @roleName, '%')";
            dp.Add("roleName", q.RoleName);
        }
        if (!string.IsNullOrEmpty(q.Status))
        {
            sql += " and r.status = @status";
            dp.Add("status", q.Status);
        }
        if (!string.IsNullOrEmpty(q.RoleKey))
        {
            sql += " and r.role_key like concat('%', @roleKey, '%')";
            dp.Add("roleKey", q.RoleKey);
        }
        if (ParamOf(q.Params, "beginTime") is { Length: > 0 } beginTime)
        {
            sql += " and date_format(r.create_time,'%Y%m%d') >= date_format(@beginTime,'%Y%m%d')";
            dp.Add("beginTime", beginTime);
        }
        if (ParamOf(q.Params, "endTime") is { Length: > 0 } endTime)
        {
            sql += " and date_format(r.create_time,'%Y%m%d') <= date_format(@endTime,'%Y%m%d')";
            dp.Add("endTime", endTime);
        }
        sql += dataScope;

        var total = pd is null ? 0 : await Db.ScalarLongAsync("select count(*) from (" + sql + ") _page_count_", dp);
        var order = "order by r.role_sort";
        if (pd is not null && !string.IsNullOrEmpty(pd.OrderBy())) order = "order by " + pd.OrderBy();
        sql += " " + order;
        if (pd is { HasPage: true })
        {
            sql += " limit @limit offset @offset";
            dp.Add("limit", pd.Limit());
            dp.Add("offset", pd.Offset());
        }
        var rows = await Db.QueryAsync<SysRole>(sql, dp);
        return (rows, total);
    }

    /// <summary>根据用户ID查询角色（对应 selectRolePermissionByUserId）。</summary>
    public static Task<List<SysRole>> SelectRolePermissionByUserIdAsync(long userId) =>
        Db.QueryAsync<SysRole>(SelectRoleVo + " where r.del_flag = '0' and ur.user_id = @userId", new { userId });

    /// <summary>根据用户ID获取角色选择框列表（对应 selectRoleListByUserId）。</summary>
    public static Task<List<long>> SelectRoleListByUserIdAsync(long userId) =>
        Db.QueryAsync<long>("""
            select r.role_id
            from sys_role r
            left join sys_user_role ur on ur.role_id = r.role_id
            left join sys_user u on u.user_id = ur.user_id
            where u.user_id = @userId
            """, new { userId });

    /// <summary>通过角色ID查询角色（对应 selectRoleById）。</summary>
    public static Task<SysRole?> SelectRoleByIdAsync(long roleId) =>
        Db.FirstAsync<SysRole>(SelectRoleVo + " where r.role_id = @roleId limit 1", new { roleId });

    /// <summary>校验角色名称是否唯一（对应 checkRoleNameUnique）。</summary>
    public static Task<SysRole?> CheckRoleNameUniqueAsync(string roleName) =>
        Db.FirstAsync<SysRole>(SelectRoleVo + " where r.role_name = @roleName and r.del_flag = '0' limit 1",
            new { roleName });

    /// <summary>校验角色权限字符是否唯一（对应 checkRoleKeyUnique）。</summary>
    public static Task<SysRole?> CheckRoleKeyUniqueAsync(string roleKey) =>
        Db.FirstAsync<SysRole>(SelectRoleVo + " where r.role_key = @roleKey and r.del_flag = '0' limit 1",
            new { roleKey });

    /// <summary>新增角色（对应 insertRole，含角色菜单关联，事务）。</summary>
    public static Task<int> InsertRoleAsync(SysRole role) => TransactionAsync(async (conn, tx) =>
    {
        var cols = new List<string>();
        var vals = new List<string>();
        var dp = new DynamicParameters();
        if (role.RoleId != 0)
        {
            cols.Add("role_id");
            vals.Add("@RoleId");
            dp.Add("RoleId", role.RoleId);
        }
        if (!string.IsNullOrEmpty(role.RoleName))
        {
            cols.Add("role_name");
            vals.Add("@RoleName");
            dp.Add("RoleName", role.RoleName);
        }
        if (!string.IsNullOrEmpty(role.RoleKey))
        {
            cols.Add("role_key");
            vals.Add("@RoleKey");
            dp.Add("RoleKey", role.RoleKey);
        }
        cols.Add("role_sort");
        vals.Add("@RoleSort");
        dp.Add("RoleSort", role.RoleSort);
        if (!string.IsNullOrEmpty(role.DataScope))
        {
            cols.Add("data_scope");
            vals.Add("@DataScope");
            dp.Add("DataScope", role.DataScope);
        }
        cols.Add("menu_check_strictly");
        vals.Add("@MenuCheckStrictly");
        dp.Add("MenuCheckStrictly", role.MenuCheckStrictly);
        cols.Add("dept_check_strictly");
        vals.Add("@DeptCheckStrictly");
        dp.Add("DeptCheckStrictly", role.DeptCheckStrictly);
        if (!string.IsNullOrEmpty(role.Status))
        {
            cols.Add("status");
            vals.Add("@Status");
            dp.Add("Status", role.Status);
        }
        if (!string.IsNullOrEmpty(role.Remark))
        {
            cols.Add("remark");
            vals.Add("@Remark");
            dp.Add("Remark", role.Remark);
        }
        if (!string.IsNullOrEmpty(role.CreateBy))
        {
            cols.Add("create_by");
            vals.Add("@CreateBy");
            dp.Add("CreateBy", role.CreateBy);
        }
        cols.Add("create_time");
        vals.Add("sysdate()");

        var sql = "insert into sys_role(" + string.Join(", ", cols) + ") values (" + string.Join(", ", vals) + ")";
        await conn.ExecuteAsync(sql, dp, tx);
        role.RoleId = await conn.ExecuteScalarAsync<long>("select last_insert_id()", null, tx);
        if (role.MenuIds is { Count: > 0 })
        {
            await BatchRoleMenuAsync(conn, tx, role.RoleId, role.MenuIds);
        }
        return 1;
    });

    /// <summary>修改角色（对应 updateRole，含角色菜单关联，事务）。</summary>
    public static Task<int> UpdateRoleAsync(SysRole role) => TransactionAsync(async (conn, tx) =>
    {
        var (sql, dp) = BuildRoleUpdate(role);
        await conn.ExecuteAsync(sql, dp, tx);
        await conn.ExecuteAsync("delete from sys_role_menu where role_id = @roleId", new { roleId = role.RoleId }, tx);
        if (role.MenuIds is { Count: > 0 })
        {
            await BatchRoleMenuAsync(conn, tx, role.RoleId, role.MenuIds);
        }
        return 1;
    });

    /// <summary>修改角色状态（对应 updateRoleStatus，仅更新角色表）。</summary>
    public static async Task<int> UpdateRoleStatusAsync(SysRole role)
    {
        var (sql, dp) = BuildRoleUpdate(role);
        return await Db.ExecuteAsync(sql, dp);
    }

    /// <summary>修改角色数据权限（对应 authDataScope，含角色部门关联，事务）。</summary>
    public static Task<int> UpdateRoleDataScopeAsync(SysRole role) => TransactionAsync(async (conn, tx) =>
    {
        var (sql, dp) = BuildRoleUpdate(role);
        await conn.ExecuteAsync(sql, dp, tx);
        await conn.ExecuteAsync("delete from sys_role_dept where role_id = @roleId", new { roleId = role.RoleId }, tx);
        if (role.DeptIds is { Count: > 0 })
        {
            await conn.ExecuteAsync("insert into sys_role_dept(role_id, dept_id) values (@RoleId, @DeptId)",
                role.DeptIds.Select(d => new { RoleId = role.RoleId, DeptId = d }), tx);
        }
        return 1;
    });

    /// <summary>通过角色ID删除角色（对应 deleteRoleById，逻辑删除，事务）。</summary>
    public static Task<int> DeleteRoleByIdAsync(long roleId) => TransactionAsync(async (conn, tx) =>
    {
        await conn.ExecuteAsync("delete from sys_role_menu where role_id = @roleId", new { roleId }, tx);
        await conn.ExecuteAsync("delete from sys_role_dept where role_id = @roleId", new { roleId }, tx);
        return await conn.ExecuteAsync("update sys_role set del_flag = '2' where role_id = @roleId", new { roleId }, tx);
    });

    /// <summary>批量删除角色（对应 deleteRoleByIds，逻辑删除，事务）。</summary>
    public static Task<int> DeleteRoleByIdsAsync(List<long> roleIds) => TransactionAsync(async (conn, tx) =>
    {
        if (roleIds.Count == 0) return 0;
        await conn.ExecuteAsync("delete from sys_role_menu where role_id in @roleIds", new { roleIds }, tx);
        await conn.ExecuteAsync("delete from sys_role_dept where role_id in @roleIds", new { roleIds }, tx);
        return await conn.ExecuteAsync("update sys_role set del_flag = '2' where role_id in @roleIds", new { roleIds }, tx);
    });

    /// <summary>查询菜单使用数量（对应 checkMenuExistRole，true 表示已分配角色）。</summary>
    public static async Task<bool> CheckMenuExistRoleAsync(long menuId) =>
        await Db.ScalarLongAsync("select count(1) from sys_role_menu where menu_id = @menuId", new { menuId }) > 0;

    /// <summary>通过角色ID查询角色使用数量（对应 countUserRoleByRoleId）。</summary>
    public static Task<long> CountUserRoleByRoleIdAsync(long roleId) =>
        Db.ScalarLongAsync("select count(1) from sys_user_role where role_id = @roleId", new { roleId });

    /// <summary>根据条件分页查询已分配用户角色列表（对应 selectAllocatedList）。</summary>
    public static async Task<(List<SysUser> Rows, long Total)> SelectAllocatedListAsync(
        SysUser q, string dataScope, PageDomain? pd)
    {
        var sql = SelectAuthUserVo + " where u.del_flag = '0' and r.role_id = @roleId";
        var dp = new DynamicParameters();
        dp.Add("roleId", q.RoleId ?? 0);
        if (!string.IsNullOrEmpty(q.UserName))
        {
            sql += " and u.user_name like concat('%', @userName, '%')";
            dp.Add("userName", q.UserName);
        }
        if (!string.IsNullOrEmpty(q.Phonenumber))
        {
            sql += " and u.phonenumber like concat('%', @phonenumber, '%')";
            dp.Add("phonenumber", q.Phonenumber);
        }
        sql += dataScope;

        var total = pd is null ? 0 : await Db.ScalarLongAsync("select count(*) from (" + sql + ") _page_count_", dp);
        if (pd is not null && !string.IsNullOrEmpty(pd.OrderBy())) sql += " order by " + pd.OrderBy();
        if (pd is { HasPage: true })
        {
            sql += " limit @limit offset @offset";
            dp.Add("limit", pd.Limit());
            dp.Add("offset", pd.Offset());
        }
        var rows = await Db.QueryAsync<SysUser>(sql, dp);
        return (rows, total);
    }

    /// <summary>根据条件分页查询未分配用户角色列表（对应 selectUnallocatedList）。</summary>
    public static async Task<(List<SysUser> Rows, long Total)> SelectUnallocatedListAsync(
        SysUser q, string dataScope, PageDomain? pd)
    {
        var roleId = q.RoleId ?? 0;
        var sql = SelectAuthUserVo + """
             where u.del_flag = '0' and (r.role_id != @roleId or r.role_id is null)
            and u.user_id not in (select u.user_id from sys_user u inner join sys_user_role ur on u.user_id = ur.user_id and ur.role_id = @roleId)
            """;
        var dp = new DynamicParameters();
        dp.Add("roleId", roleId);
        if (!string.IsNullOrEmpty(q.UserName))
        {
            sql += " and u.user_name like concat('%', @userName, '%')";
            dp.Add("userName", q.UserName);
        }
        if (!string.IsNullOrEmpty(q.Phonenumber))
        {
            sql += " and u.phonenumber like concat('%', @phonenumber, '%')";
            dp.Add("phonenumber", q.Phonenumber);
        }
        sql += dataScope;

        var total = pd is null ? 0 : await Db.ScalarLongAsync("select count(*) from (" + sql + ") _page_count_", dp);
        if (pd is not null && !string.IsNullOrEmpty(pd.OrderBy())) sql += " order by " + pd.OrderBy();
        if (pd is { HasPage: true })
        {
            sql += " limit @limit offset @offset";
            dp.Add("limit", pd.Limit());
            dp.Add("offset", pd.Offset());
        }
        var rows = await Db.QueryAsync<SysUser>(sql, dp);
        return (rows, total);
    }

    /// <summary>取消授权用户角色（对应 deleteAuthUser）。</summary>
    public static Task<int> DeleteAuthUserAsync(long userId, long roleId) =>
        Db.ExecuteAsync("delete from sys_user_role where user_id = @userId and role_id = @roleId", new { userId, roleId });

    /// <summary>批量取消授权用户角色（对应 deleteAuthUsers）。</summary>
    public static Task<int> DeleteAuthUsersAsync(long roleId, List<long> userIds)
    {
        if (userIds.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("delete from sys_user_role where role_id = @roleId and user_id in @userIds",
            new { roleId, userIds });
    }

    /// <summary>批量选择授权用户角色（对应 insertAuthUsers）。</summary>
    public static Task<int> InsertAuthUsersAsync(long roleId, List<long> userIds)
    {
        if (userIds.Count == 0) return Task.FromResult(0);
        return Db.ExecuteAsync("insert into sys_user_role(user_id, role_id) values (@UserId, @RoleId)",
            userIds.Select(u => new { UserId = u, RoleId = roleId }));
    }

    private static async Task BatchRoleMenuAsync(MySqlConnection conn, MySqlTransaction tx, long roleId,
        List<long> menuIds)
    {
        await conn.ExecuteAsync("insert into sys_role_menu(role_id, menu_id) values (@RoleId, @MenuId)",
            menuIds.Select(m => new { RoleId = roleId, MenuId = m }), tx);
    }

    private static (string Sql, DynamicParameters Param) BuildRoleUpdate(SysRole role)
    {
        var sets = new List<string>();
        var dp = new DynamicParameters();
        if (!string.IsNullOrEmpty(role.RoleName))
        {
            sets.Add("role_name = @RoleName");
            dp.Add("RoleName", role.RoleName);
        }
        if (!string.IsNullOrEmpty(role.RoleKey))
        {
            sets.Add("role_key = @RoleKey");
            dp.Add("RoleKey", role.RoleKey);
        }
        sets.Add("role_sort = @RoleSort");
        dp.Add("RoleSort", role.RoleSort);
        if (!string.IsNullOrEmpty(role.DataScope))
        {
            sets.Add("data_scope = @DataScope");
            dp.Add("DataScope", role.DataScope);
        }
        sets.Add("menu_check_strictly = @MenuCheckStrictly");
        dp.Add("MenuCheckStrictly", role.MenuCheckStrictly);
        sets.Add("dept_check_strictly = @DeptCheckStrictly");
        dp.Add("DeptCheckStrictly", role.DeptCheckStrictly);
        if (!string.IsNullOrEmpty(role.Status))
        {
            sets.Add("status = @Status");
            dp.Add("Status", role.Status);
        }
        if (!string.IsNullOrEmpty(role.Remark))
        {
            sets.Add("remark = @Remark");
            dp.Add("Remark", role.Remark);
        }
        if (!string.IsNullOrEmpty(role.UpdateBy))
        {
            sets.Add("update_by = @UpdateBy");
            dp.Add("UpdateBy", role.UpdateBy);
        }
        sets.Add("update_time = sysdate()");
        dp.Add("RoleId", role.RoleId);
        return ("update sys_role set " + string.Join(", ", sets) + " where role_id = @RoleId", dp);
    }

    private static string? ParamOf(Dictionary<string, object?>? parameters, string key) =>
        parameters is not null && parameters.TryGetValue(key, out var v) ? v?.ToString() : null;
}
