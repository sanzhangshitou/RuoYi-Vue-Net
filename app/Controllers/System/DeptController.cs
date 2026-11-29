// 部门管理控制器（对应 Go 版 dept_controller.go）。
namespace RuoYi.Controllers;

using Microsoft.AspNetCore.Mvc;
using RuoYi.Attributes;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Middleware;
using RuoYi.Models;
using RuoYi.Services;

[ApiController]
public sealed class DeptController : ControllerBase
{
    [HttpGet("/system/dept/list")]
    [RequiresPermission("system:dept:list")]
    public async Task<AjaxResult> List([FromQuery] long? deptId, [FromQuery] long? parentId,
        [FromQuery] string? deptName, [FromQuery] string? status)
    {
        var loginUser = RequireLoginUser();
        var query = new SysDept
        {
            DeptId = deptId ?? 0,
            ParentId = parentId ?? 0,
            DeptName = deptName ?? "",
            Status = status
        };
        var depts = await DeptService.SelectDeptListAsync(query, loginUser.User!);
        return AjaxResult.SuccessData(depts);
    }

    [HttpGet("/system/dept/list/exclude/{deptId:long}")]
    [RequiresPermission("system:dept:list")]
    public async Task<AjaxResult> ExcludeChild(long deptId)
    {
        var loginUser = RequireLoginUser();
        var depts = await DeptService.SelectDeptListAsync(new SysDept(), loginUser.User!);
        var deptIdText = deptId.ToString();
        var filtered = depts
            .Where(d => d.DeptId != deptId)
            .Where(d => !(d.Ancestors ?? "").Split(',').Any(a => a.Trim() == deptIdText))
            .ToList();
        return AjaxResult.SuccessData(filtered);
    }

    [HttpPut("/system/dept/updateSort")]
    [RequiresPermission("system:dept:edit")]
    [OperLog("保存部门排序", BusinessTypes.Update)]
    public async Task<AjaxResult> UpdateSort([FromBody] DeptSortBody? body)
    {
        if (body is null) throw new BizException("参数不完整");
        await DeptService.UpdateDeptSortAsync(
            (body.DeptIds ?? "").Split(',').ToList(),
            (body.OrderNums ?? "").Split(',').ToList());
        return AjaxResult.Success();
    }

    [HttpGet("/system/dept/{deptId:long}")]
    [RequiresPermission("system:dept:query")]
    public async Task<AjaxResult> GetInfo(long deptId)
    {
        var loginUser = RequireLoginUser();
        await DeptService.CheckDeptDataScopeAsync(deptId, loginUser.User!);
        var dept = await DeptService.SelectDeptByIdAsync(deptId);
        return AjaxResult.SuccessData(dept);
    }

    [HttpPost("/system/dept")]
    [RequiresPermission("system:dept:add")]
    [OperLog("部门管理", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysDept? dept)
    {
        if (dept is null) throw new BizException("部门信息不完整");
        var loginUser = RequireLoginUser();
        DeptService.ValidateDept(dept);
        if (!await DeptService.CheckDeptNameUniqueAsync(dept))
        {
            return AjaxResult.Error("新增部门'" + dept.DeptName + "'失败，部门名称已存在");
        }
        dept.CreateBy = loginUser.User!.UserName;
        var rows = await DeptService.InsertDeptAsync(dept);
        return ToAjax(rows);
    }

    [HttpPut("/system/dept")]
    [RequiresPermission("system:dept:edit")]
    [OperLog("部门管理", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Edit([FromBody] SysDept? dept)
    {
        if (dept is null) throw new BizException("部门信息不完整");
        var loginUser = RequireLoginUser();
        DeptService.ValidateDept(dept);
        await DeptService.CheckDeptDataScopeAsync(dept.DeptId, loginUser.User!);
        if (!await DeptService.CheckDeptNameUniqueAsync(dept))
        {
            return AjaxResult.Error("修改部门'" + dept.DeptName + "'失败，部门名称已存在");
        }
        if (dept.ParentId == dept.DeptId)
        {
            return AjaxResult.Error("修改部门'" + dept.DeptName + "'失败，上级部门不能是自己");
        }
        if (dept.Status == "1")
        {
            var children = await DeptService.SelectNormalChildrenDeptByIdAsync(dept.DeptId);
            if (children > 0)
            {
                return AjaxResult.Error("该部门包含未停用的子部门！");
            }
        }
        dept.UpdateBy = loginUser.User!.UserName;
        var rows = await DeptService.UpdateDeptAsync(dept);
        return ToAjax(rows);
    }

    [HttpDelete("/system/dept/{deptId:long}")]
    [RequiresPermission("system:dept:remove")]
    [OperLog("部门管理", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove(long deptId)
    {
        var loginUser = RequireLoginUser();
        if (await DeptService.HasChildByDeptIdAsync(deptId))
        {
            return AjaxResult.Warn("存在下级部门,不允许删除");
        }
        if (await DeptService.CheckDeptExistUserAsync(deptId))
        {
            return AjaxResult.Warn("部门存在用户,不允许删除");
        }
        await DeptService.CheckDeptDataScopeAsync(deptId, loginUser.User!);
        var rows = await DeptService.DeleteDeptByIdAsync(deptId);
        return ToAjax(rows);
    }

    private LoginUser RequireLoginUser()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        if (loginUser.User is null) throw new BizException("认证失败，无法访问系统资源", 401);
        return loginUser;
    }

    private static AjaxResult ToAjax(int rows) => rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
}

/// <summary>部门排序请求体（对应 updateSort 的 deptIds/orderNums）。</summary>
public sealed class DeptSortBody
{
    public string DeptIds { get; set; } = "";
    public string? OrderNums { get; set; }
}
