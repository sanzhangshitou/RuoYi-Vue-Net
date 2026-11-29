// 菜单仓储（对应 Java 版 SysMenuMapper / Go 版 MenuRepo）。
namespace RuoYi.Repositories;

using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class MenuRepository
{
    internal const string SelectMenuVo =
        "select menu_id, menu_name, parent_id, order_num, path, component, `query`, route_name, is_frame, is_cache, " +
        "menu_type, visible, status, perms, icon, create_by, create_time, update_by, update_time, remark from sys_menu";

    /// <summary>查询所有菜单（对应 selectMenuTreeAll）。</summary>
    public static Task<List<SysMenu>> SelectMenuTreeAllAsync() =>
        Db.QueryAsync<SysMenu>(SelectMenuVo +
            " where menu_type in ('M', 'C') and status = 0 order by parent_id, order_num");

    /// <summary>根据用户ID查询菜单（对应 selectMenuTreeByUserId）。</summary>
    public static Task<List<SysMenu>> SelectMenuTreeByUserIdAsync(long userId) =>
        Db.QueryAsync<SysMenu>("""
            select distinct m.menu_id, m.menu_name, m.parent_id, m.order_num, m.path, m.component, m.`query`,
                   m.route_name, m.is_frame, m.is_cache, m.menu_type, m.visible, m.status, m.perms, m.icon
            from sys_menu m
            left join sys_role_menu rm on m.menu_id = rm.menu_id
            left join sys_user_role ur on rm.role_id = ur.role_id
            left join sys_role ro on ur.role_id = ro.role_id
            left join sys_user u on ur.user_id = u.user_id
            where u.user_id = @userId and m.menu_type in ('M', 'C') and m.status = 0 and ro.status = 0
            order by m.parent_id, m.order_num
            """, new { userId });

    /// <summary>菜单列表（对应 selectMenuList / selectMenuListByUserId）。</summary>
    public static async Task<List<SysMenu>> SelectMenuListAsync(SysMenu query, long userId)
    {
        var sql = SelectMenuVo + " where 1=1";
        var args = new List<object?>();
        if (!string.IsNullOrEmpty(query.MenuName))
        {
            sql += " and menu_name like concat('%', @menuName, '%')";
            args.Add(query.MenuName);
        }
        if (!string.IsNullOrEmpty(query.Visible))
        {
            sql += " and visible = @visible";
            args.Add(query.Visible);
        }
        if (!string.IsNullOrEmpty(query.Status))
        {
            sql += " and status = @status";
            args.Add(query.Status);
        }
        if (userId != 1)
        {
            sql += " and menu_id in (select rm.menu_id from sys_role_menu rm " +
                   "left join sys_user_role ur on ur.role_id = rm.role_id where ur.user_id = @userId)";
            args.Add(userId);
        }
        sql += " order by parent_id, order_num";
        return await Db.QueryAsync<SysMenu>(sql, new { menuName = query.MenuName, visible = query.Visible, status = query.Status, userId });
    }

    public static async Task<SysMenu?> SelectMenuByIdAsync(long menuId) =>
        await Db.FirstAsync<SysMenu>(SelectMenuVo + " where menu_id = @menuId", new { menuId });
}
