// 菜单权限仓储（对应 Java 版 SysMenuMapper/SysRoleMapper 权限查询）。
namespace RuoYi.Repositories;

using RuoYi.Infrastructure;

public static class MenuPermRepository
{
    public static async Task<List<string>> SelectMenuPermsByUserIdAsync(long userId)
    {
        var perms = await Db.QueryAsync<string?>("""
            select distinct m.perms
            from sys_menu m
            left join sys_role_menu rm on m.menu_id = rm.menu_id
            left join sys_user_role ur on rm.role_id = ur.role_id
            left join sys_role r on r.role_id = ur.role_id
            where m.status = '0' and r.status = '0' and ur.user_id = @userId
            """, new { userId });
        return perms.Where(p => p != null).Select(p => p!).ToList();
    }

    public static async Task<List<string>> SelectMenuPermsByRoleIdAsync(long roleId)
    {
        var perms = await Db.QueryAsync<string?>("""
            select distinct m.perms
            from sys_menu m
            left join sys_role_menu rm on m.menu_id = rm.menu_id
            where m.status = '0' and rm.role_id = @roleId
            """, new { roleId });
        return perms.Where(p => p != null).Select(p => p!).ToList();
    }

    public static async Task<List<string>> SelectRolePermissionByUserIdAsync(long userId)
    {
        var keys = await Db.QueryAsync<string?>("""
            select distinct r.role_key
            from sys_role r
            left join sys_user_role ur on ur.role_id = r.role_id
            left join sys_user u on u.user_id = ur.user_id
            left join sys_dept d on u.dept_id = d.dept_id
            where r.del_flag = '0' and ur.user_id = @userId
            """, new { userId });

        var result = new List<string>();
        foreach (var k in keys.Where(k => !string.IsNullOrEmpty(k)))
        {
            result.AddRange(k!.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0));
        }
        return result;
    }
}
