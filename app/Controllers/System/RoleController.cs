// 角色管理控制器（对应 Go 版 role_controller.go）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class RoleController : ControllerBase
{
    [HttpGet("/system/role/list")]
    [RequiresPermission("system:role:list")]
    public async Task<TableData> List([FromQuery] long? roleId, [FromQuery] string? roleName,
        [FromQuery] string? roleKey, [FromQuery] string? status,
        [FromQuery(Name = "params[beginTime]")] string? beginTime,
        [FromQuery(Name = "params[endTime]")] string? endTime)
    {
        var loginUser = RequireLoginUser();
        var query = BuildQuery(roleId, roleName, roleKey, status, beginTime, endTime);
        var (rows, total) = await RoleService.SelectRoleListAsync(query, loginUser.User!, PageDomain.From(HttpContext));
        return TableData.Of(rows, total);
    }

    [HttpPost("/system/role/export")]
    [RequiresPermission("system:role:export")]
    [OperLog("角色管理", BusinessTypes.Export)]
    public async Task<FileContentResult> Export([FromQuery] long? roleId, [FromQuery] string? roleName,
        [FromQuery] string? roleKey, [FromQuery] string? status,
        [FromQuery(Name = "params[beginTime]")] string? beginTime,
        [FromQuery(Name = "params[endTime]")] string? endTime)
    {
        var loginUser = RequireLoginUser();
        var query = BuildQuery(roleId, roleName, roleKey, status, beginTime, endTime);
        var (rows, _) = await RoleService.SelectRoleListAsync(query, loginUser.User!, null);
        return ExcelHelper.ExportFile(RoleService.BuildRoleExportRows(rows), "Sheet1", "角色数据");
    }

    [HttpPut("/system/role/dataScope")]
    [RequiresPermission("system:role:edit")]
    [OperLog("角色管理", BusinessTypes.Update)]
    public async Task<AjaxResult> DataScope([FromBody] SysRole? role)
    {
        if (role is null) throw new BizException("角色信息不完整");
        var loginUser = RequireLoginUser();
        RoleService.CheckRoleAllowed(role);
        await RoleService.CheckRoleDataScopeAsync(new[] { role.RoleId }, loginUser.User!);
        var rows = await RoleService.AuthDataScopeAsync(role);
        return ToAjax(rows);
    }

    [HttpPut("/system/role/changeStatus")]
    [RequiresPermission("system:role:edit")]
    [OperLog("角色管理", BusinessTypes.Update)]
    public async Task<AjaxResult> ChangeStatus([FromBody] SysRole? role)
    {
        if (role is null) throw new BizException("角色信息不完整");
        var loginUser = RequireLoginUser();
        RoleService.CheckRoleAllowed(role);
        await RoleService.CheckRoleDataScopeAsync(new[] { role.RoleId }, loginUser.User!);
        role.UpdateBy = loginUser.User!.UserName;
        var rows = await RoleService.UpdateRoleStatusAsync(role);
        return ToAjax(rows);
    }

    [HttpGet("/system/role/optionselect")]
    [RequiresPermission("system:role:query")]
    public async Task<AjaxResult> OptionSelect()
    {
        var loginUser = RequireLoginUser();
        var roles = await RoleService.SelectRoleAllAsync(loginUser.User!);
        return AjaxResult.SuccessData(roles);
    }

    [HttpGet("/system/role/authUser/allocatedList")]
    [RequiresPermission("system:role:list")]
    public async Task<TableData> AllocatedList([FromQuery] long? roleId, [FromQuery] string? userName,
        [FromQuery] string? phonenumber)
    {
        var loginUser = RequireLoginUser();
        var user = loginUser.User!;
        var query = new SysUser { RoleId = roleId, UserName = userName ?? "", Phonenumber = phonenumber ?? "" };
        var dataScope = DataScopeHelper.BuildDataScope(user, "d", "u");
        var (rows, total) = await Repositories.RoleRepository.SelectAllocatedListAsync(query, dataScope,
            PageDomain.From(HttpContext));
        return TableData.Of(rows, total);
    }

    [HttpGet("/system/role/authUser/unallocatedList")]
    [RequiresPermission("system:role:list")]
    public async Task<TableData> UnallocatedList([FromQuery] long? roleId, [FromQuery] string? userName,
        [FromQuery] string? phonenumber)
    {
        var loginUser = RequireLoginUser();
        var user = loginUser.User!;
        var query = new SysUser { RoleId = roleId, UserName = userName ?? "", Phonenumber = phonenumber ?? "" };
        var dataScope = DataScopeHelper.BuildDataScope(user, "d", "u");
        var (rows, total) = await Repositories.RoleRepository.SelectUnallocatedListAsync(query, dataScope,
            PageDomain.From(HttpContext));
        return TableData.Of(rows, total);
    }

    [HttpPut("/system/role/authUser/cancel")]
    [RequiresPermission("system:role:edit")]
    [OperLog("角色管理", BusinessTypes.Grant)]
    public async Task<AjaxResult> CancelAuthUser([FromBody] SysUserRoleBody? body)
    {
        if (body is null) throw new BizException("参数不完整");
        var rows = await RoleService.DeleteAuthUserAsync(body.UserId, body.RoleId);
        return ToAjax(rows);
    }

    [HttpPut("/system/role/authUser/cancelAll")]
    [RequiresPermission("system:role:edit")]
    [OperLog("角色管理", BusinessTypes.Grant)]
    public async Task<AjaxResult> CancelAuthUserAll([FromQuery] long roleId, [FromQuery] string? userIds)
    {
        var rows = await RoleService.DeleteAuthUsersAsync(roleId, ParseIds(userIds));
        return ToAjax(rows);
    }

    [HttpPut("/system/role/authUser/selectAll")]
    [RequiresPermission("system:role:edit")]
    [OperLog("角色管理", BusinessTypes.Grant)]
    public async Task<AjaxResult> SelectAuthUserAll([FromQuery] long roleId, [FromQuery] string? userIds)
    {
        var loginUser = RequireLoginUser();
        await RoleService.CheckRoleDataScopeAsync(new[] { roleId }, loginUser.User!);
        var rows = await RoleService.InsertAuthUsersAsync(roleId, ParseIds(userIds));
        return ToAjax(rows);
    }

    [HttpGet("/system/role/deptTree/{roleId:long}")]
    [RequiresPermission("system:role:query")]
    public async Task<AjaxResult> DeptTree(long roleId)
    {
        var loginUser = RequireLoginUser();
        var checkedKeys = await DeptService.SelectDeptListByRoleIdAsync(roleId);
        var depts = await DeptService.SelectDeptTreeListAsync(new SysDept(), loginUser.User!);
        return AjaxResult.Success().With("checkedKeys", checkedKeys).With("depts", depts);
    }

    [HttpGet("/system/role/{roleId:long}")]
    [RequiresPermission("system:role:query")]
    public async Task<AjaxResult> GetInfo(long roleId)
    {
        var loginUser = RequireLoginUser();
        await RoleService.CheckRoleDataScopeAsync(new[] { roleId }, loginUser.User!);
        var role = await RoleService.SelectRoleByIdAsync(roleId);
        return AjaxResult.SuccessData(role);
    }

    [HttpPost("/system/role")]
    [RequiresPermission("system:role:add")]
    [OperLog("角色管理", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysRole? role)
    {
        if (role is null) throw new BizException("角色信息不完整");
        var loginUser = RequireLoginUser();
        RoleService.ValidateRole(role);
        if (!await RoleService.CheckRoleNameUniqueAsync(role))
        {
            return AjaxResult.Error("新增角色'" + role.RoleName + "'失败，角色名称已存在");
        }
        if (!await RoleService.CheckRoleKeyUniqueAsync(role))
        {
            return AjaxResult.Error("新增角色'" + role.RoleName + "'失败，角色权限已存在");
        }
        role.CreateBy = loginUser.User!.UserName;
        var rows = await RoleService.InsertRoleAsync(role);
        return ToAjax(rows);
    }

    [HttpPut("/system/role")]
    [RequiresPermission("system:role:edit")]
    [OperLog("角色管理", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Edit([FromBody] SysRole? role)
    {
        if (role is null) throw new BizException("角色信息不完整");
        var loginUser = RequireLoginUser();
        RoleService.ValidateRole(role);
        RoleService.CheckRoleAllowed(role);
        await RoleService.CheckRoleDataScopeAsync(new[] { role.RoleId }, loginUser.User!);
        if (!await RoleService.CheckRoleNameUniqueAsync(role))
        {
            return AjaxResult.Error("修改角色'" + role.RoleName + "'失败，角色名称已存在");
        }
        if (!await RoleService.CheckRoleKeyUniqueAsync(role))
        {
            return AjaxResult.Error("修改角色'" + role.RoleName + "'失败，角色权限已存在");
        }
        role.UpdateBy = loginUser.User!.UserName;
        var rows = await RoleService.UpdateRoleAsync(role);
        if (rows > 0)
        {
            TokenService.RefreshPermissionByRoleId(role.RoleId);
            return AjaxResult.Success();
        }
        return AjaxResult.Error("修改角色'" + role.RoleName + "'失败，请联系管理员");
    }

    [HttpDelete("/system/role/{roleIds}")]
    [RequiresPermission("system:role:remove")]
    [OperLog("角色管理", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove(string roleIds)
    {
        var loginUser = RequireLoginUser();
        var rows = await RoleService.DeleteRoleByIdsAsync(ParseIds(roleIds), loginUser.User!);
        return ToAjax(rows);
    }

    private LoginUser RequireLoginUser()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        if (loginUser.User is null) throw new BizException("认证失败，无法访问系统资源", 401);
        return loginUser;
    }

    private static SysRole BuildQuery(long? roleId, string? roleName, string? roleKey, string? status,
        string? beginTime, string? endTime)
    {
        var query = new SysRole
        {
            RoleId = roleId ?? 0,
            RoleName = roleName ?? "",
            RoleKey = roleKey ?? "",
            Status = status
        };
        if (!string.IsNullOrEmpty(beginTime) || !string.IsNullOrEmpty(endTime))
        {
            query.Params = new Dictionary<string, object?>();
            if (!string.IsNullOrEmpty(beginTime)) query.Params["beginTime"] = beginTime;
            if (!string.IsNullOrEmpty(endTime)) query.Params["endTime"] = endTime;
        }
        return query;
    }

    private static List<long> ParseIds(string? raw) =>
        string.IsNullOrEmpty(raw)
            ? new List<long>()
            : raw.Split(',').Select(s => long.TryParse(s.Trim(), out var id) ? id : 0).Where(id => id > 0).ToList();

    private static AjaxResult ToAjax(int rows) => rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
}

/// <summary>用户角色关联请求体（对应 Java 版 SysUserRole）。</summary>
public sealed class SysUserRoleBody
{
    public long UserId { get; set; }
    public long RoleId { get; set; }
}
