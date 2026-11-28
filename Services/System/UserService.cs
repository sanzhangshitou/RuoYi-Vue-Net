// 用户业务（对应 Go 版 app/Services/System/user_service.go / Java 版 SysUserServiceImpl）。
// 用户模块自身的角色/部门数据权限校验与树构建在此实现，避免依赖尚未完成的其他模块。
namespace RuoYi.Services;

using System.Text;
using RuoYi.Auth;
using RuoYi.Common;
using RuoYi.Entities;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

public static class UserService
{
    /// <summary>根据条件分页查询用户列表（对应 selectUserList，@DataScope(deptAlias="d", userAlias="u")）。</summary>
    public static async Task<(List<SysUser> List, long Total)> SelectUserListAsync(SysUser q, SysUser loginUser,
        PageDomain? pd)
    {
        var dataScope = DataScopeHelper.BuildDataScope(loginUser, "d", "u");
        return await UserRepository.SelectUserListAsync(q, dataScope, pd);
    }

    /// <summary>通过用户ID查询用户（含部门与角色）。</summary>
    public static Task<SysUser?> SelectUserByIdAsync(long userId) => UserRepository.SelectUserByIdAsync(userId);

    /// <summary>通过用户名查询用户（含部门与角色）。</summary>
    public static Task<SysUser?> SelectUserByUserNameAsync(string userName) =>
        UserRepository.SelectUserByUserNameAsync(userName);

    /// <summary>查询用户所属角色组（对应 selectUserRoleGroup）。</summary>
    public static async Task<string> SelectUserRoleGroupAsync(string userName)
    {
        var roles = await UserLookupRepository.SelectRolesByUserNameAsync(userName);
        return string.Join(",", roles.Select(r => r.RoleName));
    }

    /// <summary>查询用户所属岗位组（对应 selectUserPostGroup）。</summary>
    public static async Task<string> SelectUserPostGroupAsync(string userName)
    {
        var posts = await UserLookupRepository.SelectPostsByUserNameAsync(userName);
        return string.Join(",", posts.Select(p => p.PostName));
    }

    /// <summary>校验用户名称是否唯一（对应 checkUserNameUnique）。</summary>
    public static async Task<bool> CheckUserNameUniqueAsync(SysUser user)
    {
        var userId = user.UserId == 0 ? -1 : user.UserId;
        var info = await UserRepository.CheckUserNameUniqueAsync(user.UserName);
        return info is null || info.UserId == userId;
    }

    /// <summary>校验手机号码是否唯一（对应 checkPhoneUnique）。</summary>
    public static async Task<bool> CheckPhoneUniqueAsync(SysUser user)
    {
        var userId = user.UserId == 0 ? -1 : user.UserId;
        var info = await UserRepository.CheckPhoneUniqueAsync(user.Phonenumber ?? "");
        return info is null || info.UserId == userId;
    }

    /// <summary>校验邮箱是否唯一（对应 checkEmailUnique）。</summary>
    public static async Task<bool> CheckEmailUniqueAsync(SysUser user)
    {
        var userId = user.UserId == 0 ? -1 : user.UserId;
        var info = await UserRepository.CheckEmailUniqueAsync(user.Email ?? "");
        return info is null || info.UserId == userId;
    }

    /// <summary>校验用户是否允许操作（对应 checkUserAllowed）。</summary>
    public static void CheckUserAllowed(SysUser user)
    {
        if (user.UserId != 0 && user.IsAdmin())
        {
            throw new BizException("不允许操作超级管理员用户");
        }
    }

    /// <summary>校验用户是否有数据权限（对应 checkUserDataScope）。</summary>
    public static async Task CheckUserDataScopeAsync(long userId, SysUser loginUser)
    {
        if (loginUser.IsAdmin()) return;
        var (users, _) = await SelectUserListAsync(new SysUser { UserId = userId }, loginUser, null);
        if (users.Count == 0)
        {
            throw new BizException("没有权限访问用户数据！");
        }
    }

    /// <summary>校验角色是否有数据权限（对应 checkRoleDataScope）。</summary>
    public static async Task CheckRoleDataScopeAsync(List<long>? roleIds, SysUser loginUser)
    {
        if (loginUser.IsAdmin() || roleIds is null) return;
        foreach (var roleId in roleIds)
        {
            var roles = await SelectRoleListAsync(new SysRole { RoleId = roleId }, loginUser);
            if (roles.Count == 0)
            {
                throw new BizException("没有权限访问角色数据！");
            }
        }
    }

    /// <summary>校验部门是否有数据权限（对应 checkDeptDataScope）。</summary>
    public static async Task CheckDeptDataScopeAsync(long deptId, SysUser loginUser)
    {
        if (loginUser.IsAdmin() || deptId == 0) return;
        var depts = await UserLookupRepository.SelectDeptListAsync(new SysDept { DeptId = deptId },
            DataScopeHelper.BuildDataScope(loginUser, "d", ""));
        if (depts.Count == 0)
        {
            throw new BizException("没有权限访问部门数据！");
        }
    }

    /// <summary>用户字段校验（对应 SysUser 上的 Bean Validation 注解）。</summary>
    public static void ValidateUser(SysUser user)
    {
        if (string.IsNullOrEmpty(user.UserName))
        {
            throw new BizException("用户账号不能为空");
        }
        if (user.UserName.Length > 30)
        {
            throw new BizException("用户账号长度不能超过30个字符");
        }
        if ((user.NickName ?? "").Length > 30)
        {
            throw new BizException("用户昵称长度不能超过30个字符");
        }
        if (!string.IsNullOrEmpty(user.Email) && !StringUtil.EmailValid(user.Email))
        {
            throw new BizException("邮箱格式不正确");
        }
        if ((user.Email ?? "").Length > 50)
        {
            throw new BizException("邮箱长度不能超过50个字符");
        }
        if ((user.Phonenumber ?? "").Length > 11)
        {
            throw new BizException("手机号码长度不能超过11个字符");
        }
    }

    /// <summary>新增保存用户信息（对应 insertUser，事务）。</summary>
    public static Task<int> InsertUserAsync(SysUser user) => UserRepository.InsertUserWithRelationsAsync(user);

    /// <summary>修改保存用户信息（对应 updateUser，事务）。</summary>
    public static Task<int> UpdateUserAsync(SysUser user) => UserRepository.UpdateUserWithRelationsAsync(user);

    /// <summary>用户授权角色（对应 insertUserAuth，事务）。</summary>
    public static Task<int> InsertUserAuthAsync(long userId, List<long>? roleIds) =>
        UserRepository.InsertUserAuthAsync(userId, roleIds);

    /// <summary>修改用户状态（对应 updateUserStatus）。</summary>
    public static Task<int> UpdateUserStatusAsync(SysUser user) =>
        UserRepository.UpdateUserStatusAsync(user.UserId, user.Status);

    /// <summary>重置用户密码（对应 resetPwd）。</summary>
    public static Task<int> ResetPwdAsync(SysUser user) =>
        UserRepository.ResetUserPwdAsync(user.UserId, user.Password ?? "");

    /// <summary>重置用户密码（对应 resetUserPwd）。</summary>
    public static Task<int> ResetUserPwdAsync(long userId, string password) =>
        UserRepository.ResetUserPwdAsync(userId, password);

    /// <summary>修改用户个人信息（对应 updateUserProfile）。</summary>
    public static Task<int> UpdateUserProfileAsync(SysUser user) => UserRepository.UpdateUserProfileAsync(user);

    /// <summary>修改用户头像（对应 updateUserAvatar）。</summary>
    public static Task<int> UpdateUserAvatarAsync(long userId, string avatar) =>
        UserRepository.UpdateUserAvatarAsync(userId, avatar);

    /// <summary>批量删除用户信息（对应 deleteUserByIds，事务）。</summary>
    public static async Task<int> DeleteUserByIdsAsync(List<long> userIds, SysUser loginUser)
    {
        foreach (var userId in userIds)
        {
            CheckUserAllowed(new SysUser { UserId = userId });
            await CheckUserDataScopeAsync(userId, loginUser);
        }
        return await UserRepository.DeleteUserByIdsWithRelationsAsync(userIds);
    }

    /// <summary>导入用户数据（对应 importUser）。</summary>
    public static async Task<string> ImportUserAsync(List<SysUser> userList, bool isUpdateSupport, string operName,
        SysUser loginUser)
    {
        if (userList.Count == 0)
        {
            throw new BizException("导入用户数据不能为空！");
        }

        var successNum = 0;
        var failureNum = 0;
        var successMsg = new StringBuilder();
        var failureMsg = new StringBuilder();
        foreach (var user in userList)
        {
            try
            {
                var existing = await SelectUserByUserNameAsync(user.UserName);
                if (existing is null)
                {
                    ValidateUser(user);
                    await CheckDeptDataScopeAsync(user.DeptId ?? 0, loginUser);
                    var password = ConfigService.SelectConfigByKey("sys.user.initPassword");
                    user.Password = PasswordService.EncryptPassword(password);
                    user.CreateBy = operName;
                    await UserRepository.InsertUserAsync(user);
                    successNum++;
                    successMsg.Append("<br/>").Append(successNum).Append("、账号 ").Append(user.UserName)
                        .Append(" 导入成功");
                }
                else if (isUpdateSupport)
                {
                    ValidateUser(user);
                    CheckUserAllowed(existing);
                    await CheckUserDataScopeAsync(existing.UserId, loginUser);
                    await CheckDeptDataScopeAsync(user.DeptId ?? 0, loginUser);
                    user.UserId = existing.UserId;
                    user.DeptId = existing.DeptId;
                    user.UpdateBy = operName;
                    await UserRepository.UpdateUserAsync(user);
                    successNum++;
                    successMsg.Append("<br/>").Append(successNum).Append("、账号 ").Append(user.UserName)
                        .Append(" 更新成功");
                }
                else
                {
                    failureNum++;
                    failureMsg.Append("<br/>").Append(failureNum).Append("、账号 ").Append(user.UserName)
                        .Append(" 已存在");
                }
            }
            catch (Exception ex)
            {
                failureNum++;
                failureMsg.Append("<br/>").Append(failureNum).Append("、账号 ").Append(user.UserName)
                    .Append(" 导入失败：").Append(ex.Message);
            }
        }

        if (failureNum > 0)
        {
            throw new BizException("很抱歉，导入失败！共 " + failureNum + " 条数据格式不正确，错误如下：" + failureMsg);
        }
        return "恭喜您，数据已全部导入成功！共 " + successNum + " 条，数据如下：" + successMsg;
    }

    /// <summary>构建用户导出数据（对应 BuildUserExportRows）。</summary>
    public static List<UserExportRow> BuildUserExportRows(List<SysUser> list) =>
        list.Select(user => new UserExportRow
        {
            UserId = user.UserId,
            UserName = user.UserName,
            NickName = user.NickName,
            Email = user.Email,
            Phonenumber = user.Phonenumber,
            Sex = ConvertSex(user.Sex),
            Status = ConvertUserStatus(user.Status),
            LoginIp = user.LoginIp,
            LoginDate = user.LoginDate is null ? "" : Ids.DateTimeStr(user.LoginDate.Value)
        }).ToList();

    private static string? ConvertSex(string? sex) => sex switch
    {
        "0" => "男",
        "1" => "女",
        "2" => "未知",
        _ => sex
    };

    private static string? ConvertUserStatus(string? status) => status switch
    {
        "0" => "正常",
        "1" => "停用",
        _ => status
    };

    // ---------------- 角色 / 岗位 / 部门（用户模块内部使用） ----------------

    /// <summary>查询所有角色（对应 selectRoleAll，经数据权限过滤）。</summary>
    public static Task<List<SysRole>> SelectRoleAllAsync(SysUser loginUser) =>
        SelectRoleListAsync(new SysRole(), loginUser);

    /// <summary>根据用户ID查询角色并标记是否已拥有（对应 selectRolesByUserId）。</summary>
    public static async Task<List<SysRole>> SelectRolesByUserIdAsync(long userId, SysUser loginUser)
    {
        var userRoles = await UserLookupRepository.SelectRolePermissionByUserIdAsync(userId);
        var roles = await SelectRoleAllAsync(loginUser);
        foreach (var role in roles)
        {
            role.Flag = userRoles.Any(r => r.RoleId == role.RoleId);
        }
        return roles;
    }

    /// <summary>查询所有岗位（对应 selectPostAll）。</summary>
    public static Task<List<SysPost>> SelectPostAllAsync() => UserLookupRepository.SelectPostAllAsync();

    /// <summary>根据用户ID获取岗位选择框列表（对应 selectPostListByUserId）。</summary>
    public static Task<List<long>> SelectPostListByUserIdAsync(long userId) =>
        UserLookupRepository.SelectPostListByUserIdAsync(userId);

    /// <summary>查询部门下拉树结构（对应 selectDeptTreeList）。</summary>
    public static async Task<List<TreeSelect>> SelectDeptTreeListAsync(SysDept dept, SysUser loginUser)
    {
        var depts = await UserLookupRepository.SelectDeptListAsync(dept,
            DataScopeHelper.BuildDataScope(loginUser, "d", ""));
        return BuildDeptTreeSelect(depts);
    }

    private static Task<List<SysRole>> SelectRoleListAsync(SysRole q, SysUser loginUser) =>
        UserLookupRepository.SelectRoleListAsync(q, DataScopeHelper.BuildDataScope(loginUser, "d", ""));

    private static List<TreeSelect> BuildDeptTreeSelect(List<SysDept> depts)
    {
        var trees = BuildDeptTree(depts);
        return DeptsToTreeSelect(trees);
    }

    private static List<SysDept> BuildDeptTree(List<SysDept> depts)
    {
        var result = new List<SysDept>();
        var ids = depts.Select(d => d.DeptId).ToHashSet();
        foreach (var dept in depts)
        {
            if (ids.Contains(dept.ParentId)) continue;
            RecursionFn(depts, dept);
            result.Add(dept);
        }
        return result.Count == 0 ? depts : result;
    }

    private static void RecursionFn(List<SysDept> list, SysDept node)
    {
        var children = list.Where(d => d.ParentId == node.DeptId).ToList();
        node.Children = children;
        foreach (var child in children)
        {
            if (list.Any(d => d.ParentId == child.DeptId)) RecursionFn(list, child);
        }
    }

    private static List<TreeSelect> DeptsToTreeSelect(List<SysDept> depts)
    {
        var trees = new List<TreeSelect>();
        foreach (var dept in depts)
        {
            var node = new TreeSelect { Id = dept.DeptId, Label = dept.DeptName };
            if (dept.Children is { Count: > 0 }) node.Children = DeptsToTreeSelect(dept.Children);
            trees.Add(node);
        }
        return trees;
    }
}

/// <summary>用户导入行（对应 Go 版 UserImportRow，type=IMPORT/ALL 的 @Excel 列）。</summary>
public sealed class UserImportRow
{
    [ExcelColumn("部门编号", 0)] public long DeptId { get; set; }

    [ExcelColumn("登录名称", 1)] public string? UserName { get; set; }

    [ExcelColumn("用户名称", 2)] public string? NickName { get; set; }

    [ExcelColumn("用户邮箱", 3)] public string? Email { get; set; }

    [ExcelColumn("手机号码", 4)] public string? Phonenumber { get; set; }

    [ExcelColumn("用户性别", 5)] public string? Sex { get; set; }

    [ExcelColumn("账号状态", 6)] public string? Status { get; set; }

    /// <summary>转为用户实体（含字典反向转换：男/女/未知、正常/停用）。</summary>
    public SysUser ToSysUser()
    {
        var user = new SysUser
        {
            UserName = UserName ?? "",
            NickName = NickName,
            Email = Email,
            Phonenumber = Phonenumber,
            Sex = ReverseSex(Sex),
            Status = ReverseUserStatus(Status)
        };
        if (DeptId != 0) user.DeptId = DeptId;
        return user;
    }

    private static string? ReverseSex(string? sex) => sex switch
    {
        "男" => "0",
        "女" => "1",
        "未知" => "2",
        _ => sex
    };

    private static string? ReverseUserStatus(string? status) => status switch
    {
        "正常" => "0",
        "停用" => "1",
        _ => status
    };
}

/// <summary>用户导出行（对应 Go 版 UserExportRow，含字典转换）。</summary>
public sealed class UserExportRow
{
    [ExcelColumn("用户序号", 0)] public long UserId { get; set; }

    [ExcelColumn("登录名称", 1)] public string? UserName { get; set; }

    [ExcelColumn("用户名称", 2)] public string? NickName { get; set; }

    [ExcelColumn("用户邮箱", 3)] public string? Email { get; set; }

    [ExcelColumn("手机号码", 4)] public string? Phonenumber { get; set; }

    [ExcelColumn("用户性别", 5)] public string? Sex { get; set; }

    [ExcelColumn("账号状态", 6)] public string? Status { get; set; }

    [ExcelColumn("最后登录IP", 7)] public string? LoginIp { get; set; }

    [ExcelColumn("最后登录时间", 8)] public string? LoginDate { get; set; }
}
