// 用户管理控制器（对应 Go 版 app/Http/Controllers/System/user_controller.go / Java 版 SysUserController）。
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
public sealed class UserController : ControllerBase
{
    private const string ExcelSheet = "Sheet1";

    [HttpGet("/system/user/list")]
    [RequiresPermission("system:user:list")]
    public async Task<TableData> List([FromQuery] long? userId, [FromQuery] string? userName,
        [FromQuery] string? phonenumber, [FromQuery] string? status, [FromQuery] long? deptId)
    {
        var query = BuildQuery(userId, userName, phonenumber, status, deptId);
        var pd = PageDomain.From(HttpContext);
        var (rows, total) = await UserService.SelectUserListAsync(query, CurrentSysUser(), pd);
        return TableData.Of(rows, total);
    }

    [HttpPost("/system/user/export")]
    [RequiresPermission("system:user:export")]
    [OperLog("用户管理", BusinessTypes.Export)]
    public async Task<FileContentResult> Export()
    {
        var query = BuildQuery(ParseLong(QueryValue("userId")), QueryValue("userName"), QueryValue("phonenumber"),
            QueryValue("status"), ParseLong(QueryValue("deptId")));
        var (list, _) = await UserService.SelectUserListAsync(query, CurrentSysUser(), null);
        return ExcelHelper.ExportFile(UserService.BuildUserExportRows(list), ExcelSheet, "用户数据");
    }

    [HttpPost("/system/user/importData")]
    [RequiresPermission("system:user:import")]
    [OperLog("用户管理", BusinessTypes.Import)]
    public async Task<AjaxResult> ImportData()
    {
        var file = Request.Form.Files.GetFile("file");
        if (file is null) throw new BizException("上传文件不能为空");

        var updateSupport = QueryValue("updateSupport") == "true";
        var rows = new List<UserImportRow>();
        using (var ms = new MemoryStream())
        {
            await file.CopyToAsync(ms);
            ms.Position = 0;
            try
            {
                rows = ExcelHelper.Import<UserImportRow>(ms, ExcelSheet);
            }
            catch (BizException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new BizException(ex.Message);
            }
        }

        var loginUser = CurrentSysUser();
        var userList = rows.Select(r => r.ToSysUser()).ToList();
        var msg = await UserService.ImportUserAsync(userList, updateSupport, loginUser.UserName, loginUser);
        return AjaxResult.Success(msg);
    }

    [HttpPost("/system/user/importTemplate")]
    [RequiresPermission("system:user:import")]
    public FileContentResult ImportTemplate() =>
        ExcelHelper.ExportFile(new List<UserImportRow>(), ExcelSheet, "用户数据");

    [HttpGet("/system/user/deptTree")]
    [RequiresPermission("system:user:list")]
    public async Task<AjaxResult> DeptTree([FromQuery] string? deptName, [FromQuery] string? status,
        [FromQuery] long? deptId, [FromQuery] long? parentId)
    {
        var dept = new SysDept
        {
            DeptId = deptId ?? 0,
            ParentId = parentId ?? 0,
            DeptName = deptName ?? "",
            Status = status
        };
        var trees = await UserService.SelectDeptTreeListAsync(dept, CurrentSysUser());
        return AjaxResult.SuccessData(trees);
    }

    [HttpGet("/system/user/authRole/{userId:long}")]
    [RequiresPermission("system:user:query")]
    public async Task<AjaxResult> AuthRole(long userId)
    {
        var loginUser = CurrentSysUser();
        var user = await UserService.SelectUserByIdAsync(userId);
        var roles = await UserService.SelectRolesByUserIdAsync(userId, loginUser);
        if (userId != 1) roles = roles.Where(r => !r.IsAdmin()).ToList();
        var ajax = AjaxResult.Success();
        ajax.With("user", user);
        ajax.With("roles", roles);
        return ajax;
    }

    [HttpPut("/system/user/authRole")]
    [RequiresPermission("system:user:edit")]
    [OperLog("用户管理", BusinessTypes.Grant)]
    public async Task<AjaxResult> InsertAuthRole()
    {
        var userId = ParseLong(QueryValue("userId"));
        var roleIds = ParseLongList(QueryValue("roleIds"));
        var loginUser = CurrentSysUser();
        await UserService.CheckUserDataScopeAsync(userId, loginUser);
        await UserService.CheckRoleDataScopeAsync(roleIds, loginUser);
        await UserService.InsertUserAuthAsync(userId, roleIds);
        return AjaxResult.Success();
    }

    [HttpPut("/system/user/resetPwd")]
    [RequiresPermission("system:user:resetPwd")]
    [OperLog("用户管理", BusinessTypes.Update)]
    public async Task<AjaxResult> ResetPwd([FromBody] SysUser? user)
    {
        if (user is null) throw new BizException("用户信息不完整");
        var loginUser = CurrentSysUser();
        UserService.CheckUserAllowed(user);
        await UserService.CheckUserDataScopeAsync(user.UserId, loginUser);
        user.Password = PasswordService.EncryptPassword(user.Password ?? "");
        user.UpdateBy = loginUser.UserName;
        var rows = await UserService.ResetPwdAsync(user);
        return rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
    }

    [HttpPut("/system/user/changeStatus")]
    [RequiresPermission("system:user:edit")]
    [OperLog("用户管理", BusinessTypes.Update)]
    public async Task<AjaxResult> ChangeStatus([FromBody] SysUser? user)
    {
        if (user is null) throw new BizException("用户信息不完整");
        var loginUser = CurrentSysUser();
        UserService.CheckUserAllowed(user);
        await UserService.CheckUserDataScopeAsync(user.UserId, loginUser);
        user.UpdateBy = loginUser.UserName;
        var rows = await UserService.UpdateUserStatusAsync(user);
        return rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
    }

    [HttpGet("/system/user/")]
    [RequiresPermission("system:user:query")]
    public Task<AjaxResult> GetInfo() => GetInfoCore(0);

    [HttpGet("/system/user/{userId:long}")]
    [RequiresPermission("system:user:query")]
    public Task<AjaxResult> GetInfoById(long userId) => GetInfoCore(userId);

    [HttpPost("/system/user")]
    [RequiresPermission("system:user:add")]
    [OperLog("用户管理", BusinessTypes.Insert)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Add([FromBody] SysUser? user)
    {
        if (user is null) throw new BizException("用户信息不完整");
        var loginUser = CurrentSysUser();
        UserService.ValidateUser(user);
        await UserService.CheckDeptDataScopeAsync(user.DeptId ?? 0, loginUser);
        await UserService.CheckRoleDataScopeAsync(user.RoleIds, loginUser);
        if (!await UserService.CheckUserNameUniqueAsync(user))
        {
            return AjaxResult.Error("新增用户'" + user.UserName + "'失败，登录账号已存在");
        }
        if (!string.IsNullOrEmpty(user.Phonenumber) && !await UserService.CheckPhoneUniqueAsync(user))
        {
            return AjaxResult.Error("新增用户'" + user.UserName + "'失败，手机号码已存在");
        }
        if (!string.IsNullOrEmpty(user.Email) && !await UserService.CheckEmailUniqueAsync(user))
        {
            return AjaxResult.Error("新增用户'" + user.UserName + "'失败，邮箱账号已存在");
        }
        user.CreateBy = loginUser.UserName;
        user.Password = PasswordService.EncryptPassword(user.Password ?? "");
        var rows = await UserService.InsertUserAsync(user);
        return rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
    }

    [HttpPut("/system/user")]
    [RequiresPermission("system:user:edit")]
    [OperLog("用户管理", BusinessTypes.Update)]
    [RepeatSubmit(5000)]
    public async Task<AjaxResult> Edit([FromBody] SysUser? user)
    {
        if (user is null) throw new BizException("用户信息不完整");
        var loginUser = CurrentSysUser();
        UserService.ValidateUser(user);
        UserService.CheckUserAllowed(user);
        await UserService.CheckUserDataScopeAsync(user.UserId, loginUser);
        await UserService.CheckDeptDataScopeAsync(user.DeptId ?? 0, loginUser);
        await UserService.CheckRoleDataScopeAsync(user.RoleIds, loginUser);
        if (!await UserService.CheckUserNameUniqueAsync(user))
        {
            return AjaxResult.Error("修改用户'" + user.UserName + "'失败，登录账号已存在");
        }
        if (!string.IsNullOrEmpty(user.Phonenumber) && !await UserService.CheckPhoneUniqueAsync(user))
        {
            return AjaxResult.Error("修改用户'" + user.UserName + "'失败，手机号码已存在");
        }
        if (!string.IsNullOrEmpty(user.Email) && !await UserService.CheckEmailUniqueAsync(user))
        {
            return AjaxResult.Error("修改用户'" + user.UserName + "'失败，邮箱账号已存在");
        }
        user.UpdateBy = loginUser.UserName;
        var rows = await UserService.UpdateUserAsync(user);
        return rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
    }

    [HttpDelete("/system/user/{userIds}")]
    [RequiresPermission("system:user:remove")]
    [OperLog("用户管理", BusinessTypes.Delete)]
    public async Task<AjaxResult> Remove(string userIds)
    {
        var ids = ParseLongList(userIds);
        var loginUser = CurrentSysUser();
        if (ids.Contains(loginUser.UserId))
        {
            return AjaxResult.Error("当前用户不能删除");
        }
        var rows = await UserService.DeleteUserByIdsAsync(ids, loginUser);
        return rows > 0 ? AjaxResult.Success() : AjaxResult.Error("操作失败");
    }

    private async Task<AjaxResult> GetInfoCore(long userId)
    {
        var loginUser = CurrentSysUser();
        var ajax = AjaxResult.Success();
        if (userId != 0)
        {
            await UserService.CheckUserDataScopeAsync(userId, loginUser);
            var sysUser = await UserService.SelectUserByIdAsync(userId);
            if (sysUser is not null)
            {
                ajax.Data = sysUser;
                ajax.With("postIds", await UserService.SelectPostListByUserIdAsync(userId));
                ajax.With("roleIds", sysUser.Roles?.Select(r => r.RoleId).ToList() ?? new List<long>());
            }
        }

        var roles = await UserService.SelectRoleAllAsync(loginUser);
        if (userId != 1) roles = roles.Where(r => !r.IsAdmin()).ToList();
        ajax.With("roles", roles);
        ajax.With("posts", await UserService.SelectPostAllAsync());
        return ajax;
    }

    private SysUser BuildQuery(long? userId, string? userName, string? phonenumber, string? status,
        long? deptId)
    {
        var user = new SysUser
        {
            UserId = userId ?? 0,
            UserName = userName ?? "",
            Phonenumber = phonenumber,
            Status = status,
            DeptId = deptId,
            Params = ReadParams()
        };
        return user;
    }

    private Dictionary<string, object?>? ReadParams()
    {
        var beginTime = QueryValue("params[beginTime]");
        var endTime = QueryValue("params[endTime]");
        if (beginTime.Length == 0 && endTime.Length == 0) return null;
        var p = new Dictionary<string, object?>();
        if (beginTime.Length > 0) p["beginTime"] = beginTime;
        if (endTime.Length > 0) p["endTime"] = endTime;
        return p;
    }

    private SysUser CurrentSysUser()
    {
        var loginUser = CurrentUser.Require(HttpContext);
        return loginUser.User ?? throw new BizException("认证失败，无法访问系统资源", 401);
    }

    private string QueryValue(string key)
    {
        var value = Request.Query[key].ToString();
        if (!string.IsNullOrEmpty(value)) return value;
        return Request.HasFormContentType ? Request.Form[key].ToString() : "";
    }

    private static long ParseLong(string? value) => long.TryParse(value, out var n) ? n : 0;

    private static List<long> ParseLongList(string? value)
    {
        var ids = new List<long>();
        if (string.IsNullOrWhiteSpace(value)) return ids;
        foreach (var part in value.Split(','))
        {
            if (long.TryParse(part.Trim(), out var id)) ids.Add(id);
        }
        return ids;
    }
}
