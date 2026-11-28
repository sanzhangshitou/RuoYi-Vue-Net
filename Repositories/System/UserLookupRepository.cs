// 用户模块所需的角色/岗位/部门只读查询（对应 Go 版 RoleRepo / PostRepo / DeptRepo 的相关查询）。
// 用户模块自成一套查询，避免依赖尚未实现的其他模块仓储。
namespace RuoYi.Repositories;

using System.Text;
using Dapper;
using RuoYi.Infrastructure;
using RuoYi.Models;

internal static class UserLookupRepository
{
    private const string SelectRoleVo = """
        select distinct r.role_id, r.role_name, r.role_key, r.role_sort, r.data_scope, r.menu_check_strictly,
               r.dept_check_strictly, r.status, r.del_flag, r.create_time, r.remark
        from sys_role r
        left join sys_user_role ur on ur.role_id = r.role_id
        left join sys_user u on u.user_id = ur.user_id
        left join sys_dept d on u.dept_id = d.dept_id
        """;

    private const string SelectDeptVo = """
        select d.dept_id, d.parent_id, d.ancestors, d.dept_name, d.order_num, d.leader, d.phone, d.email, d.status,
               d.del_flag, d.create_by, d.create_time
        from sys_dept d
        """;

    private const string SelectPostVo = """
        select post_id, post_code, post_name, post_sort, status, create_by, create_time, remark
        from sys_post
        """;

    /// <summary>根据条件查询角色列表（对应 selectRoleList，应用数据权限，无分页）。</summary>
    public static async Task<List<SysRole>> SelectRoleListAsync(SysRole q, string dataScope)
    {
        var sql = new StringBuilder(SelectRoleVo);
        sql.Append(" where r.del_flag = '0'");
        var args = new DynamicParameters();
        if (q.RoleId != 0)
        {
            sql.Append(" and r.role_id = @roleId");
            args.Add("roleId", q.RoleId);
        }
        if (!string.IsNullOrEmpty(q.RoleName))
        {
            sql.Append(" and r.role_name like concat('%', @roleName, '%')");
            args.Add("roleName", q.RoleName);
        }
        if (!string.IsNullOrEmpty(q.Status))
        {
            sql.Append(" and r.status = @status");
            args.Add("status", q.Status);
        }
        if (!string.IsNullOrEmpty(q.RoleKey))
        {
            sql.Append(" and r.role_key like concat('%', @roleKey, '%')");
            args.Add("roleKey", q.RoleKey);
        }
        sql.Append(dataScope);
        sql.Append(" order by r.role_sort");
        return await Db.QueryAsync<SysRole>(sql.ToString(), args);
    }

    /// <summary>根据用户ID查询其拥有的角色（对应 selectRolePermissionByUserId）。</summary>
    public static Task<List<SysRole>> SelectRolePermissionByUserIdAsync(long userId) =>
        Db.QueryAsync<SysRole>(SelectRoleVo + " where r.del_flag = '0' and ur.user_id = @userId", new { userId });

    /// <summary>根据用户名查询角色（对应 selectRolesByUserName）。</summary>
    public static Task<List<SysRole>> SelectRolesByUserNameAsync(string userName) =>
        Db.QueryAsync<SysRole>(SelectRoleVo + " where r.del_flag = '0' and u.user_name = @userName", new { userName });

    /// <summary>查询所有岗位（对应 selectPostAll）。</summary>
    public static Task<List<SysPost>> SelectPostAllAsync() =>
        Db.QueryAsync<SysPost>(SelectPostVo);

    /// <summary>根据用户ID获取岗位选择框列表（对应 selectPostListByUserId）。</summary>
    public static Task<List<long>> SelectPostListByUserIdAsync(long userId) =>
        Db.QueryAsync<long>("""
            select p.post_id
            from sys_post p
            left join sys_user_post up on up.post_id = p.post_id
            left join sys_user u on u.user_id = up.user_id
            where u.user_id = @userId
            """, new { userId });

    /// <summary>根据用户名查询岗位（对应 selectPostsByUserName）。</summary>
    public static Task<List<SysPost>> SelectPostsByUserNameAsync(string userName) =>
        Db.QueryAsync<SysPost>("""
            select p.post_id, p.post_name, p.post_code
            from sys_post p
            left join sys_user_post up on up.post_id = p.post_id
            left join sys_user u on u.user_id = up.user_id
            where u.user_name = @userName
            """, new { userName });

    /// <summary>根据条件查询部门列表（对应 selectDeptList，应用数据权限，无分页）。</summary>
    public static async Task<List<SysDept>> SelectDeptListAsync(SysDept q, string dataScope)
    {
        var sql = new StringBuilder(SelectDeptVo);
        sql.Append(" where d.del_flag = '0'");
        var args = new DynamicParameters();
        if (q.DeptId != 0)
        {
            sql.Append(" and dept_id = @deptId");
            args.Add("deptId", q.DeptId);
        }
        if (q.ParentId != 0)
        {
            sql.Append(" and parent_id = @parentId");
            args.Add("parentId", q.ParentId);
        }
        if (!string.IsNullOrEmpty(q.DeptName))
        {
            sql.Append(" and dept_name like concat('%', @deptName, '%')");
            args.Add("deptName", q.DeptName);
        }
        if (!string.IsNullOrEmpty(q.Status))
        {
            sql.Append(" and status = @status");
            args.Add("status", q.Status);
        }
        sql.Append(dataScope);
        sql.Append(" order by d.parent_id, d.order_num");
        return await Db.QueryAsync<SysDept>(sql.ToString(), args);
    }
}
