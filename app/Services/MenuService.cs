// 菜单业务核心（对应 Java 版 SysMenuServiceImpl.buildMenus / 权限查询，Go 版 MenuService）。
namespace RuoYi.Services;

using RuoYi.Entities;
using RuoYi.Models;
using RuoYi.Repositories;

public static partial class MenuService
{
    /// <summary>根据用户ID查询菜单树（对应 selectMenuTreeByUserId）。</summary>
    public static async Task<List<SysMenu>> SelectMenuTreeByUserIdAsync(long userId)
    {
        var menus = userId == 1
            ? await MenuRepository.SelectMenuTreeAllAsync()
            : await MenuRepository.SelectMenuTreeByUserIdAsync(userId);
        return GetChildPerms(menus, RouterConstants.MenuRootId);
    }

    /// <summary>构建前端路由（对应 buildMenus）。</summary>
    public static List<RouterVo> BuildMenus(List<SysMenu> menus)
    {
        var routers = new List<RouterVo>();
        foreach (var menu in menus)
        {
            var router = new RouterVo
            {
                Hidden = menu.Visible == "1",
                Name = GetRouteName(menu),
                Path = GetRouterPath(menu),
                Component = GetComponent(menu),
                Query = string.IsNullOrEmpty(menu.Query) ? null : menu.Query,
                Meta = MetaVo.Of(menu.MenuName, menu.Icon, menu.IsCache == "1", menu.Path)
            };

            var children = menu.Children;
            if (children is { Count: > 0 } && menu.MenuType == RouterConstants.TypeDir)
            {
                router.AlwaysShow = true;
                router.Redirect = "noRedirect";
                router.Children = BuildMenus(children);
            }
            else if (IsMenuFrame(menu))
            {
                router.Meta = null;
                router.Children = new List<RouterVo>
                {
                    new()
                    {
                        Path = menu.Path,
                        Component = menu.Component ?? "",
                        Name = GetRouteName2(menu.RouteName, menu.Path),
                        Meta = MetaVo.Of(menu.MenuName, menu.Icon, menu.IsCache == "1", menu.Path),
                        Query = string.IsNullOrEmpty(menu.Query) ? null : menu.Query
                    }
                };
            }
            else if (menu.ParentId == RouterConstants.MenuRootId && IsInnerLink(menu))
            {
                router.Meta = new MetaVo { Title = menu.MenuName, Icon = menu.Icon };
                router.Path = "/";
                var routerPath = InnerLinkReplaceEach(menu.Path);
                router.Children = new List<RouterVo>
                {
                    new()
                    {
                        Path = routerPath,
                        Component = RouterConstants.InnerLink,
                        Name = GetRouteName2(menu.RouteName, routerPath),
                        Meta = new MetaVo { Title = menu.MenuName, Icon = menu.Icon, Link = menu.Path }
                    }
                };
            }
            routers.Add(router);
        }
        return routers;
    }

    public static async Task<List<string>> SelectRolePermissionByUserIdAsync(long userId) =>
        await MenuPermRepository.SelectRolePermissionByUserIdAsync(userId);

    // 同步包装（登录/权限计算为同步流程）
    public static List<string> SelectRolePermissionByUserId(long userId) =>
        SelectRolePermissionByUserIdAsync(userId).GetAwaiter().GetResult();

    public static async Task<List<string>> SelectMenuPermsByUserIdAsync(long userId) =>
        SplitPerms(await MenuPermRepository.SelectMenuPermsByUserIdAsync(userId));

    public static async Task<List<string>> SelectMenuPermsByRoleIdAsync(long roleId) =>
        SplitPerms(await MenuPermRepository.SelectMenuPermsByRoleIdAsync(roleId));

    public static List<string> SelectMenuPermsByUserId(long userId) =>
        SelectMenuPermsByUserIdAsync(userId).GetAwaiter().GetResult();

    public static List<string> SelectMenuPermsByRoleId(long roleId) =>
        SelectMenuPermsByRoleIdAsync(roleId).GetAwaiter().GetResult();

    private static List<string> SplitPerms(IEnumerable<string> perms)
    {
        var seen = new HashSet<string>();
        var result = new List<string>();
        foreach (var perm in perms)
        {
            foreach (var p in perm.Split(','))
            {
                var v = p.Trim();
                if (v.Length > 0 && seen.Add(v)) result.Add(v);
            }
        }
        return result;
    }

    public static string GetRouteName(SysMenu menu) =>
        IsMenuFrame(menu) ? "" : GetRouteName2(menu.RouteName, menu.Path);

    public static string GetRouteName2(string? name, string path) =>
        RouterConstants.Capitalize(string.IsNullOrWhiteSpace(name) ? path : name);

    public static string GetRouterPath(SysMenu menu)
    {
        var routerPath = menu.Path;
        if (menu.ParentId != RouterConstants.MenuRootId && IsInnerLink(menu))
        {
            routerPath = InnerLinkReplaceEach(routerPath);
        }
        if (menu.ParentId == RouterConstants.MenuRootId &&
            menu.MenuType == RouterConstants.TypeDir &&
            menu.IsFrame == RouterConstants.NoFrame)
        {
            routerPath = "/" + menu.Path;
        }
        else if (IsMenuFrame(menu))
        {
            routerPath = "/";
        }
        return routerPath;
    }

    public static string GetComponent(SysMenu menu)
    {
        if (!string.IsNullOrEmpty(menu.Component) && !IsMenuFrame(menu)) return menu.Component!;
        if (string.IsNullOrEmpty(menu.Component) && menu.ParentId != RouterConstants.MenuRootId && IsInnerLink(menu))
            return RouterConstants.InnerLink;
        if (string.IsNullOrEmpty(menu.Component) && IsParentView(menu)) return RouterConstants.ParentView;
        return RouterConstants.Layout;
    }

    public static bool IsMenuFrame(SysMenu menu) =>
        menu.ParentId == RouterConstants.MenuRootId &&
        menu.MenuType == RouterConstants.TypeMenu &&
        menu.IsFrame == RouterConstants.NoFrame;

    public static bool IsParentView(SysMenu menu) =>
        menu.ParentId != RouterConstants.MenuRootId && menu.MenuType == RouterConstants.TypeDir;

    public static bool IsInnerLink(SysMenu menu) =>
        menu.IsFrame == RouterConstants.NoFrame && IsHttp(menu.Path);

    public static bool IsHttp(string? path) =>
        !string.IsNullOrEmpty(path) && (path.StartsWith("http://") || path.StartsWith("https://"));

    public static string InnerLinkReplaceEach(string path) =>
        path.Replace("http://", "").Replace("https://", "").Replace("www.", "").Replace(".", "/").Replace(":", "/");

    private static List<SysMenu> GetChildPerms(List<SysMenu> list, long parentId)
    {
        var result = new List<SysMenu>();
        foreach (var menu in list)
        {
            if (menu.ParentId != parentId) continue;
            RecursionFn(list, menu);
            result.Add(menu);
        }
        return result;
    }

    private static void RecursionFn(List<SysMenu> list, SysMenu node)
    {
        var children = GetChildList(list, node);
        node.Children = children;
        foreach (var child in children)
        {
            if (GetChildList(list, child).Count > 0) RecursionFn(list, child);
        }
    }

    private static List<SysMenu> GetChildList(List<SysMenu> list, SysMenu node) =>
        list.Where(m => m.ParentId == node.MenuId).ToList();
}
