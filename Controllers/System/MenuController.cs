// 菜单管理控制器（对应 Go 版 menu_controller.go）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class MenuController : ControllerBase
{
    [HttpGet("/system/menu/list")]
    [RequiresPermission("system:menu:list")]
    public async Task<AjaxResult> List([FromQuery] string? menuName, [FromQuery] string? visible,
        [FromQuery] string? status)
    {
        var loginUser = RequireLoginUser();
        var menus = await MenuService.SelectMenuListAsync(BuildQuery(menuName, visible, status),
            loginUser.User!.UserId);
        return AjaxResult.SuccessData(menus);
    }

    [HttpGet("/system/menu/treeselect")]
    public async Task<AjaxResult> Treeselect([FromQuery] string? menuName, [FromQuery] string? visible,
        [FromQuery] string? status)
    {
        var loginUser = RequireLoginUser();
        var menus = await MenuService.SelectMenuListAsync(BuildQuery(menuName, visible, status),
            loginUser.User!.UserId);
        return AjaxResult.SuccessData(MenuService.BuildMenuTreeSelect(menus));
    }

    [HttpGet("/system/menu/roleMenuTreeselect/{roleId:long}")]
    public async Task<AjaxResult> RoleMenuTreeselect(long roleId)
    {
        var loginUser = RequireLoginUser();
        var menus = await MenuService.SelectMenuListAsync(new SysMenu(), loginUser.User!.UserId);
        var checkedKeys = await MenuService.SelectMenuListByRoleIdAsync(roleId);
        return AjaxResult.Success()
            .With("checkedKeys", checkedKeys)
            .With("menus", MenuService.BuildMenuTreeSelect(menus));
    }

    [HttpPut("/system/menu/updateSort")]
    [RequiresPermission("system:menu:edit")]
    [OperLog("保存菜单排序", BusinessTypes.Update)]
    public async Task<AjaxResult> UpdateSort([FromBody] MenuSortBody? body)
    {
        if (body is null) throw new BizException("参数不完整");
        await MenuService.UpdateMenuSortAsync(
            (body.MenuIds ?? "").Split(',').ToList(),
            (body.OrderNums ?? "").Split(',').ToList());
        return AjaxResult.Success();
    }

    [HttpGet("/system/menu/{menuId:long}")]
    [RequiresPermission("system:menu:query")]
    public async Task<AjaxResult> GetInfo(long menuId)
    {
        var menu = await MenuService.SelectMenuByIdAsync(menuId);
        return AjaxResult.SuccessData(menu);
    }

    [HttpPost("/system/menu")]
    [RequiresPermission("system:menu:add")]
    [OperLog("菜单管理", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysMenu? menu)
    {
        if (menu is null) throw new BizException("菜单信息不完整");
        var loginUser = RequireLoginUser();
        MenuService.ValidateMenu(menu);
        if (!await MenuService.CheckMenuNameUniqueAsync(menu))
        {
            return AjaxResult.Error("新增菜单'" + menu.MenuName + "'失败，菜单名称已存在");
        }
        if (menu.IsFrame == "0" && !MenuService.IsHttp(menu.Path))
        {
            return AjaxResult.Error("新增菜单'" + menu.MenuName + "'失败，地址必须以http(s)://开头");
        }
        if (!await MenuService.CheckRouteConfigUniqueAsync(menu))
        {
            return AjaxResult.Error("新增菜单'" + menu.MenuName + "'失败，路由名称或地址已存在");
        }
        menu.CreateBy = loginUser.User!.UserName;
        var rows = await MenuService.InsertMenuAsync(menu);
        return ToAjax(rows);
    }

    [HttpPut("/system/menu")]
    [RequiresPermission("system:menu:edit")]
    [OperLog("菜单管理", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Edit([FromBody] SysMenu? menu)
    {
        if (menu is null) throw new BizException("菜单信息不完整");
        var loginUser = RequireLoginUser();
        MenuService.ValidateMenu(menu);
        if (!await MenuService.CheckMenuNameUniqueAsync(menu))
        {
            return AjaxResult.Error("修改菜单'" + menu.MenuName + "'失败，菜单名称已存在");
        }
        if (menu.IsFrame == "0" && !MenuService.IsHttp(menu.Path))
        {
            return AjaxResult.Error("修改菜单'" + menu.MenuName + "'失败，地址必须以http(s)://开头");
        }
        if (await MenuService.CheckParentCycleAsync(menu))
        {
            return AjaxResult.Error("修改菜单'" + menu.MenuName + "'失败，上级菜单不能选择自己或自己的子菜单");
        }
        if (!await MenuService.CheckRouteConfigUniqueAsync(menu))
        {
            return AjaxResult.Error("修改菜单'" + menu.MenuName + "'失败，路由名称或地址已存在");
        }
        menu.UpdateBy = loginUser.User!.UserName;
        var rows = await MenuService.UpdateMenuAsync(menu);
        return ToAjax(rows);
    }

    [HttpDelete("/system/menu/{menuId:long}")]
    [RequiresPermission("system:menu:remove")]
    [OperLog("菜单管理", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove(long menuId)
    {
        if (await MenuService.HasChildByMenuIdAsync(menuId))
        {
            return AjaxResult.Warn("存在子菜单,不允许删除");
        }
        if (await MenuService.CheckMenuExistRoleAsync(menuId))
        {
            return AjaxResult.Warn("菜单已分配,不允许删除");
        }
        var rows = await MenuService.DeleteMenuByIdAsync(menuId);
        return ToAjax(rows);
    }

    private LoginUser RequireLoginUser()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        if (loginUser.User is null) throw new BizException("认证失败，无法访问系统资源", 401);
        return loginUser;
    }

    private static SysMenu BuildQuery(string? menuName, string? visible, string? status) => new()
    {
        MenuName = menuName ?? "",
        Visible = visible,
        Status = status
    };

    private static AjaxResult ToAjax(int rows) => rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
}

/// <summary>菜单排序请求体（对应 updateSort 的 menuIds/orderNums）。</summary>
public sealed class MenuSortBody
{
    public string MenuIds { get; set; } = "";
    public string? OrderNums { get; set; }
}
