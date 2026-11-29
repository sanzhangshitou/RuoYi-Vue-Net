// 菜单仓储 CRUD（对应 Go 版 menu_repository.go 的增删改与校验查询）。
namespace RuoYi.Repositories;

using Dapper;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class MenuRepository
{
    /// <summary>根据角色ID查询菜单（对应 selectMenuListByRoleId）。</summary>
    public static async Task<List<long>> SelectMenuListByRoleIdAsync(long roleId, bool menuCheckStrictly)
    {
        var sql = """
            select m.menu_id
            from sys_menu m
            left join sys_role_menu rm on m.menu_id = rm.menu_id
            where rm.role_id = @roleId
            """;
        var dp = new DynamicParameters();
        dp.Add("roleId", roleId);
        if (menuCheckStrictly)
        {
            sql += " and m.menu_id not in (select m.parent_id from sys_menu m inner join sys_role_menu rm on m.menu_id = rm.menu_id and rm.role_id = @roleId)";
        }
        sql += " order by m.parent_id, m.order_num";
        return await Db.QueryAsync<long>(sql, dp);
    }

    /// <summary>是否存在菜单子节点（对应 hasChildByMenuId）。</summary>
    public static Task<long> HasChildByMenuIdAsync(long menuId) =>
        Db.ScalarLongAsync("select count(1) from sys_menu where parent_id = @menuId", new { menuId });

    /// <summary>校验菜单名称是否唯一（对应 checkMenuNameUnique）。</summary>
    public static Task<SysMenu?> CheckMenuNameUniqueAsync(string menuName, long parentId) =>
        Db.FirstAsync<SysMenu>(SelectMenuVo + " where menu_name = @menuName and parent_id = @parentId limit 1",
            new { menuName, parentId });

    /// <summary>根据路由地址或路由名称查询菜单（对应 selectMenusByPathOrRouteName）。</summary>
    public static Task<List<SysMenu>> SelectMenusByPathOrRouteNameAsync(string path, string routeName) =>
        Db.QueryAsync<SysMenu>(
            SelectMenuVo + " where menu_type in ('M', 'C') and (path = @path or path = @routeName or route_name = @path or route_name = @routeName)",
            new { path, routeName });

    /// <summary>新增菜单（对应 insertMenu，动态列插入）。</summary>
    public static Task<int> InsertMenuAsync(SysMenu menu)
    {
        var cols = new List<string>();
        var vals = new List<string>();
        var dp = new DynamicParameters();
        if (menu.MenuId != 0)
        {
            cols.Add("menu_id");
            vals.Add("@MenuId");
            dp.Add("MenuId", menu.MenuId);
        }
        if (menu.ParentId != 0)
        {
            cols.Add("parent_id");
            vals.Add("@ParentId");
            dp.Add("ParentId", menu.ParentId);
        }
        if (!string.IsNullOrEmpty(menu.MenuName))
        {
            cols.Add("menu_name");
            vals.Add("@MenuName");
            dp.Add("MenuName", menu.MenuName);
        }
        cols.Add("order_num");
        vals.Add("@OrderNum");
        dp.Add("OrderNum", menu.OrderNum);
        if (!string.IsNullOrEmpty(menu.Path))
        {
            cols.Add("path");
            vals.Add("@Path");
            dp.Add("Path", menu.Path);
        }
        if (!string.IsNullOrEmpty(menu.Component))
        {
            cols.Add("component");
            vals.Add("@Component");
            dp.Add("Component", menu.Component);
        }
        if (!string.IsNullOrEmpty(menu.Query))
        {
            cols.Add("`query`");
            vals.Add("@Query");
            dp.Add("Query", menu.Query);
        }
        if (!string.IsNullOrEmpty(menu.RouteName))
        {
            cols.Add("route_name");
            vals.Add("@RouteName");
            dp.Add("RouteName", menu.RouteName);
        }
        if (!string.IsNullOrEmpty(menu.IsFrame))
        {
            cols.Add("is_frame");
            vals.Add("@IsFrame");
            dp.Add("IsFrame", menu.IsFrame);
        }
        if (!string.IsNullOrEmpty(menu.IsCache))
        {
            cols.Add("is_cache");
            vals.Add("@IsCache");
            dp.Add("IsCache", menu.IsCache);
        }
        if (!string.IsNullOrEmpty(menu.MenuType))
        {
            cols.Add("menu_type");
            vals.Add("@MenuType");
            dp.Add("MenuType", menu.MenuType);
        }
        cols.Add("visible");
        vals.Add("@Visible");
        dp.Add("Visible", menu.Visible);
        cols.Add("status");
        vals.Add("@Status");
        dp.Add("Status", menu.Status);
        if (!string.IsNullOrEmpty(menu.Perms))
        {
            cols.Add("perms");
            vals.Add("@Perms");
            dp.Add("Perms", menu.Perms);
        }
        if (!string.IsNullOrEmpty(menu.Icon))
        {
            cols.Add("icon");
            vals.Add("@Icon");
            dp.Add("Icon", menu.Icon);
        }
        if (!string.IsNullOrEmpty(menu.Remark))
        {
            cols.Add("remark");
            vals.Add("@Remark");
            dp.Add("Remark", menu.Remark);
        }
        if (!string.IsNullOrEmpty(menu.CreateBy))
        {
            cols.Add("create_by");
            vals.Add("@CreateBy");
            dp.Add("CreateBy", menu.CreateBy);
        }
        cols.Add("create_time");
        vals.Add("sysdate()");

        var sql = "insert into sys_menu(" + string.Join(", ", cols) + ") values (" + string.Join(", ", vals) + ")";
        return Db.ExecuteAsync(sql, dp);
    }

    /// <summary>修改菜单（对应 updateMenu，动态 set）。</summary>
    public static Task<int> UpdateMenuAsync(SysMenu menu)
    {
        var sets = new List<string>();
        var dp = new DynamicParameters();
        if (!string.IsNullOrEmpty(menu.MenuName))
        {
            sets.Add("menu_name = @MenuName");
            dp.Add("MenuName", menu.MenuName);
        }
        sets.Add("parent_id = @ParentId");
        dp.Add("ParentId", menu.ParentId);
        sets.Add("order_num = @OrderNum");
        dp.Add("OrderNum", menu.OrderNum);
        if (!string.IsNullOrEmpty(menu.Path))
        {
            sets.Add("path = @Path");
            dp.Add("Path", menu.Path);
        }
        sets.Add("component = @Component");
        dp.Add("Component", menu.Component);
        sets.Add("`query` = @Query");
        dp.Add("Query", menu.Query);
        sets.Add("route_name = @RouteName");
        dp.Add("RouteName", menu.RouteName);
        if (!string.IsNullOrEmpty(menu.IsFrame))
        {
            sets.Add("is_frame = @IsFrame");
            dp.Add("IsFrame", menu.IsFrame);
        }
        if (!string.IsNullOrEmpty(menu.IsCache))
        {
            sets.Add("is_cache = @IsCache");
            dp.Add("IsCache", menu.IsCache);
        }
        if (!string.IsNullOrEmpty(menu.MenuType))
        {
            sets.Add("menu_type = @MenuType");
            dp.Add("MenuType", menu.MenuType);
        }
        sets.Add("visible = @Visible");
        dp.Add("Visible", menu.Visible);
        sets.Add("status = @Status");
        dp.Add("Status", menu.Status);
        sets.Add("perms = @Perms");
        dp.Add("Perms", menu.Perms);
        if (!string.IsNullOrEmpty(menu.Icon))
        {
            sets.Add("icon = @Icon");
            dp.Add("Icon", menu.Icon);
        }
        if (!string.IsNullOrEmpty(menu.Remark))
        {
            sets.Add("remark = @Remark");
            dp.Add("Remark", menu.Remark);
        }
        if (!string.IsNullOrEmpty(menu.UpdateBy))
        {
            sets.Add("update_by = @UpdateBy");
            dp.Add("UpdateBy", menu.UpdateBy);
        }
        sets.Add("update_time = sysdate()");
        dp.Add("MenuId", menu.MenuId);
        return Db.ExecuteAsync("update sys_menu set " + string.Join(", ", sets) + " where menu_id = @MenuId", dp);
    }

    /// <summary>保存菜单排序（对应 updateMenuSort）。</summary>
    public static Task<int> UpdateMenuSortAsync(long menuId, int orderNum) =>
        Db.ExecuteAsync("update sys_menu set order_num = @orderNum where menu_id = @menuId", new { orderNum, menuId });

    /// <summary>删除菜单（对应 deleteMenuById，物理删除）。</summary>
    public static Task<int> DeleteMenuByIdAsync(long menuId) =>
        Db.ExecuteAsync("delete from sys_menu where menu_id = @menuId", new { menuId });
}
