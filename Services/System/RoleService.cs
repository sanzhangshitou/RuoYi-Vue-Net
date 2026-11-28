// 角色业务（对应 Go 版 app/Services/System/role_service.go）。
namespace RuoYi.Services;

using RuoYi.Common;
using RuoYi.Infrastructure;
using RuoYi.Models;
using RuoYi.Repositories;

public static partial class RoleService
{
    /// <summary>根据条件分页查询角色数据（对应 selectRoleList，dataScope deptAlias="d"）。</summary>
    public static Task<(List<SysRole> Rows, long Total)> SelectRoleListAsync(
        SysRole role, SysUser loginUser, PageDomain? pd)
    {
        var dataScope = DataScopeHelper.BuildDataScope(loginUser, "d", "");
        return RoleRepository.SelectRoleListAsync(role, dataScope, pd);
    }

    /// <summary>查询所有角色（对应 selectRoleAll，经数据权限过滤）。</summary>
    public static async Task<List<SysRole>> SelectRoleAllAsync(SysUser loginUser)
    {
        var (rows, _) = await SelectRoleListAsync(new SysRole(), loginUser, null);
        return rows;
    }

    /// <summary>通过角色ID查询角色（对应 selectRoleById）。</summary>
    public static Task<SysRole?> SelectRoleByIdAsync(long roleId) => RoleRepository.SelectRoleByIdAsync(roleId);

    /// <summary>校验角色名称是否唯一（对应 checkRoleNameUnique）。</summary>
    public static async Task<bool> CheckRoleNameUniqueAsync(SysRole role)
    {
        var roleId = role.RoleId == 0 ? -1 : role.RoleId;
        var info = await RoleRepository.CheckRoleNameUniqueAsync(role.RoleName);
        return info is null || info.RoleId == roleId;
    }

    /// <summary>校验角色权限字符是否唯一（对应 checkRoleKeyUnique）。</summary>
    public static async Task<bool> CheckRoleKeyUniqueAsync(SysRole role)
    {
        var roleId = role.RoleId == 0 ? -1 : role.RoleId;
        var info = await RoleRepository.CheckRoleKeyUniqueAsync(role.RoleKey);
        return info is null || info.RoleId == roleId;
    }

    /// <summary>校验角色是否允许操作（对应 checkRoleAllowed）。</summary>
    public static void CheckRoleAllowed(SysRole role)
    {
        if (role.RoleId != 0 && role.IsAdmin())
        {
            throw new BizException("不允许操作超级管理员角色");
        }
    }

    /// <summary>校验角色是否有数据权限（对应 checkRoleDataScope）。</summary>
    public static async Task CheckRoleDataScopeAsync(IEnumerable<long> roleIds, SysUser loginUser)
    {
        if (loginUser.IsAdmin()) return;
        foreach (var roleId in roleIds)
        {
            var (rows, _) = await SelectRoleListAsync(new SysRole { RoleId = roleId }, loginUser, null);
            if (rows.Count == 0)
            {
                throw new BizException("没有权限访问角色数据！");
            }
        }
    }

    /// <summary>角色字段校验（对应 SysRole 上的 Bean Validation 注解）。</summary>
    public static void ValidateRole(SysRole role)
    {
        if (string.IsNullOrEmpty(role.RoleName)) throw new BizException("角色名称不能为空");
        if (role.RoleName.Length > 30) throw new BizException("角色名称长度不能超过30个字符");
        if (string.IsNullOrEmpty(role.RoleKey)) throw new BizException("权限字符不能为空");
        if (role.RoleKey.Length > 100) throw new BizException("权限字符长度不能超过100个字符");
    }

    /// <summary>新增保存角色信息（对应 insertRole，事务）。</summary>
    public static Task<int> InsertRoleAsync(SysRole role) => RoleRepository.InsertRoleAsync(role);

    /// <summary>修改保存角色信息（对应 updateRole，事务）。</summary>
    public static Task<int> UpdateRoleAsync(SysRole role) => RoleRepository.UpdateRoleAsync(role);

    /// <summary>修改角色状态（对应 updateRoleStatus，部分更新保留原配置）。</summary>
    public static async Task<int> UpdateRoleStatusAsync(SysRole role)
    {
        await MergeRoleConfigAsync(role);
        return await RoleRepository.UpdateRoleStatusAsync(role);
    }

    /// <summary>修改数据权限信息（对应 authDataScope，事务）。</summary>
    public static async Task<int> AuthDataScopeAsync(SysRole role)
    {
        await MergeRoleConfigAsync(role);
        return await RoleRepository.UpdateRoleDataScopeAsync(role);
    }

    /// <summary>批量删除角色信息（对应 deleteRoleByIds，事务）。</summary>
    public static async Task<int> DeleteRoleByIdsAsync(IEnumerable<long> roleIds, SysUser loginUser)
    {
        var ids = roleIds.ToList();
        foreach (var roleId in ids)
        {
            CheckRoleAllowed(new SysRole { RoleId = roleId });
            await CheckRoleDataScopeAsync(new[] { roleId }, loginUser);
            var role = await SelectRoleByIdAsync(roleId);
            if (await RoleRepository.CountUserRoleByRoleIdAsync(roleId) > 0)
            {
                throw new BizException((role?.RoleName ?? "") + "已分配,不能删除");
            }
        }
        return await RoleRepository.DeleteRoleByIdsAsync(ids);
    }

    /// <summary>通过角色ID查询角色使用数量（对应 countUserRoleByRoleId）。</summary>
    public static Task<long> CountUserRoleByRoleIdAsync(long roleId) =>
        RoleRepository.CountUserRoleByRoleIdAsync(roleId);

    /// <summary>取消授权用户角色（对应 deleteAuthUser）。</summary>
    public static Task<int> DeleteAuthUserAsync(long userId, long roleId) =>
        RoleRepository.DeleteAuthUserAsync(userId, roleId);

    /// <summary>批量取消授权用户角色（对应 deleteAuthUsers）。</summary>
    public static Task<int> DeleteAuthUsersAsync(long roleId, List<long> userIds) =>
        RoleRepository.DeleteAuthUsersAsync(roleId, userIds);

    /// <summary>批量选择授权用户角色（对应 insertAuthUsers）。</summary>
    public static Task<int> InsertAuthUsersAsync(long roleId, List<long> userIds) =>
        RoleRepository.InsertAuthUsersAsync(roleId, userIds);

    /// <summary>构建角色导出数据（对应 BuildRoleExportRows，含字典转换）。</summary>
    public static List<RoleExportRow> BuildRoleExportRows(List<SysRole> list) =>
        list.Select(role => new RoleExportRow
        {
            RoleId = role.RoleId,
            RoleName = role.RoleName,
            RoleKey = role.RoleKey,
            RoleSort = role.RoleSort,
            DataScope = ConvertDataScope(role.DataScope),
            Status = ConvertRoleStatus(role.Status)
        }).ToList();

    private static async Task MergeRoleConfigAsync(SysRole role)
    {
        var existing = await RoleRepository.SelectRoleByIdAsync(role.RoleId);
        if (existing is null) return;
        role.RoleSort = existing.RoleSort;
        role.MenuCheckStrictly = existing.MenuCheckStrictly;
        role.DeptCheckStrictly = existing.DeptCheckStrictly;
    }

    private static string ConvertDataScope(string? dataScope) => dataScope switch
    {
        "1" => "所有数据权限",
        "2" => "自定义数据权限",
        "3" => "本部门数据权限",
        "4" => "本部门及以下数据权限",
        "5" => "仅本人数据权限",
        _ => dataScope ?? ""
    };

    private static string ConvertRoleStatus(string? status) => status switch
    {
        "0" => "正常",
        "1" => "停用",
        _ => status ?? ""
    };
}

/// <summary>角色导出行（对应 SysRole 的 @Excel 导出列）。</summary>
public sealed class RoleExportRow
{
    [ExcelColumn("角色序号", 0)] public long RoleId { get; set; }
    [ExcelColumn("角色名称", 1)] public string? RoleName { get; set; }
    [ExcelColumn("角色权限", 2)] public string? RoleKey { get; set; }
    [ExcelColumn("角色排序", 3)] public int RoleSort { get; set; }
    [ExcelColumn("数据范围", 4)] public string? DataScope { get; set; }
    [ExcelColumn("角色状态", 5)] public string? Status { get; set; }
}
