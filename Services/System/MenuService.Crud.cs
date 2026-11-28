// 菜单业务 CRUD（对应 Go 版 menu_service.go 的增删改、树结构与校验部分）。
namespace RuoYi.Services;

using RuoYi.Common;
using RuoYi.Entities;
using RuoYi.Models;
using RuoYi.Repositories;

public static partial class MenuService
{
    /// <summary>查询系统菜单列表（对应 selectMenuList，userId=1 显示全部）。</summary>
    public static Task<List<SysMenu>> SelectMenuListAsync(SysMenu menu, long userId) =>
        MenuRepository.SelectMenuListAsync(menu, userId);

    /// <summary>根据菜单ID查询信息（对应 selectMenuById）。</summary>
    public static Task<SysMenu?> SelectMenuByIdAsync(long menuId) => MenuRepository.SelectMenuByIdAsync(menuId);

    /// <summary>根据角色ID查询菜单树信息（对应 selectMenuListByRoleId）。</summary>
    public static async Task<List<long>> SelectMenuListByRoleIdAsync(long roleId)
    {
        var role = await RoleRepository.SelectRoleByIdAsync(roleId);
        var menuCheckStrictly = role is not null && role.MenuCheckStrictly;
        return await MenuRepository.SelectMenuListByRoleIdAsync(roleId, menuCheckStrictly);
    }

    /// <summary>构建前端所需要树结构（对应 buildMenuTree）。</summary>
    public static List<SysMenu> BuildMenuTree(List<SysMenu> menus)
    {
        var exists = menus.Select(m => m.MenuId).ToHashSet();
        var result = new List<SysMenu>();
        foreach (var menu in menus)
        {
            if (exists.Contains(menu.ParentId)) continue;
            RecursionMenu(menus, menu);
            result.Add(menu);
        }
        return result.Count == 0 ? menus : result;
    }

    /// <summary>构建前端所需要下拉树结构（对应 buildMenuTreeSelect）。</summary>
    public static List<TreeSelect> BuildMenuTreeSelect(List<SysMenu> menus) =>
        MenusToTreeSelect(BuildMenuTree(menus));

    private static List<TreeSelect> MenusToTreeSelect(List<SysMenu> menus)
    {
        var result = new List<TreeSelect>();
        foreach (var menu in menus)
        {
            var children = menu.Children is { Count: > 0 } ? MenusToTreeSelect(menu.Children) : null;
            result.Add(new TreeSelect { Id = menu.MenuId, Label = menu.MenuName, Children = children });
        }
        return result;
    }

    private static void RecursionMenu(List<SysMenu> list, SysMenu node)
    {
        var children = list.Where(m => m.ParentId == node.MenuId).ToList();
        node.Children = children;
        foreach (var child in children)
        {
            if (list.Any(m => m.ParentId == child.MenuId)) RecursionMenu(list, child);
        }
    }

    /// <summary>是否存在菜单子节点（对应 hasChildByMenuId）。</summary>
    public static async Task<bool> HasChildByMenuIdAsync(long menuId) =>
        await MenuRepository.HasChildByMenuIdAsync(menuId) > 0;

    /// <summary>查询菜单使用数量（对应 checkMenuExistRole，true 表示已分配角色）。</summary>
    public static Task<bool> CheckMenuExistRoleAsync(long menuId) => RoleRepository.CheckMenuExistRoleAsync(menuId);

    /// <summary>新增保存菜单信息（对应 insertMenu）。</summary>
    public static Task<int> InsertMenuAsync(SysMenu menu) => MenuRepository.InsertMenuAsync(menu);

    /// <summary>修改保存菜单信息（对应 updateMenu）。</summary>
    public static Task<int> UpdateMenuAsync(SysMenu menu) => MenuRepository.UpdateMenuAsync(menu);

    /// <summary>保存菜单排序（对应 updateMenuSort）。</summary>
    public static async Task UpdateMenuSortAsync(List<string> menuIds, List<string> orderNums)
    {
        for (var i = 0; i < menuIds.Count; i++)
        {
            if (!long.TryParse(menuIds[i], out var menuId) ||
                i >= orderNums.Count || !int.TryParse(orderNums[i], out var orderNum))
            {
                throw new BizException("保存排序异常，请联系管理员");
            }
            await MenuRepository.UpdateMenuSortAsync(menuId, orderNum);
        }
    }

    /// <summary>删除菜单管理信息（对应 deleteMenuById）。</summary>
    public static Task<int> DeleteMenuByIdAsync(long menuId) => MenuRepository.DeleteMenuByIdAsync(menuId);

    /// <summary>校验菜单名称是否唯一（对应 checkMenuNameUnique）。</summary>
    public static async Task<bool> CheckMenuNameUniqueAsync(SysMenu menu)
    {
        var menuId = menu.MenuId == 0 ? -1 : menu.MenuId;
        var info = await MenuRepository.CheckMenuNameUniqueAsync(menu.MenuName, menu.ParentId);
        return info is null || info.MenuId == menuId;
    }

    /// <summary>校验路由名称是否唯一（对应 checkRouteConfigUnique）。</summary>
    public static async Task<bool> CheckRouteConfigUniqueAsync(SysMenu menu)
    {
        var menuId = menu.MenuId;
        var parentId = menu.ParentId;
        var path = menu.Path;
        var routeName = string.IsNullOrEmpty(menu.RouteName) ? path : menu.RouteName;
        List<SysMenu> list;
        try
        {
            list = await MenuRepository.SelectMenusByPathOrRouteNameAsync(path, routeName);
        }
        catch
        {
            return false;
        }

        foreach (var sysMenu in list)
        {
            if (sysMenu.MenuId == menuId) continue;
            var dbParentId = sysMenu.ParentId;
            var dbPath = sysMenu.Path;
            var dbRouteName = string.IsNullOrEmpty(sysMenu.RouteName) ? dbPath : sysMenu.RouteName;
            if (string.Equals(path, dbPath, StringComparison.OrdinalIgnoreCase) && parentId == dbParentId)
            {
                return false;
            }
            if (string.Equals(path, dbPath, StringComparison.OrdinalIgnoreCase) &&
                parentId == RouterConstants.MenuRootId)
            {
                return false;
            }
            if (string.Equals(routeName, dbRouteName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>校验上级菜单是否为自己或自己的子菜单（对应 checkParentCycle）。</summary>
    public static async Task<bool> CheckParentCycleAsync(SysMenu menu)
    {
        var menuId = menu.MenuId;
        var parentId = menu.ParentId;
        List<SysMenu> allMenus;
        try
        {
            allMenus = await MenuRepository.SelectMenuListAsync(new SysMenu(), 1);
        }
        catch
        {
            return false;
        }
        var parentMap = allMenus.ToDictionary(m => m.MenuId, m => m.ParentId);
        var visited = new HashSet<long>();
        var currentId = parentId;
        while (currentId != 0 && visited.Add(currentId))
        {
            if (menuId == currentId) return true;
            if (!parentMap.TryGetValue(currentId, out var next)) break;
            currentId = next;
        }
        return false;
    }

    /// <summary>菜单字段校验（对应 SysMenu 上的 Bean Validation 注解）。</summary>
    public static void ValidateMenu(SysMenu menu)
    {
        if (string.IsNullOrEmpty(menu.MenuName)) throw new BizException("菜单名称不能为空");
        if (menu.MenuName.Length > 50) throw new BizException("菜单名称长度不能超过50个字符");
        if ((menu.Path?.Length ?? 0) > 200) throw new BizException("路由地址不能超过200个字符");
        if ((menu.Component?.Length ?? 0) > 200) throw new BizException("组件路径不能超过255个字符");
        if (string.IsNullOrEmpty(menu.MenuType)) throw new BizException("菜单类型不能为空");
        if ((menu.Perms?.Length ?? 0) > 100) throw new BizException("权限标识长度不能超过100个字符");
    }
}
