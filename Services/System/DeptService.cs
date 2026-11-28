// 部门业务（对应 Go 版 app/Services/System/dept_service.go）。
namespace RuoYi.Services;

using RuoYi.Common;
using RuoYi.Entities;
using RuoYi.Models;
using RuoYi.Repositories;

public static partial class DeptService
{
    private const string StatusNormal = "0";

    /// <summary>查询部门管理数据（对应 selectDeptList，dataScope deptAlias="d"）。</summary>
    public static Task<List<SysDept>> SelectDeptListAsync(SysDept dept, SysUser loginUser)
    {
        var dataScope = DataScopeHelper.BuildDataScope(loginUser, "d", "");
        return DeptRepository.SelectDeptListAsync(dept, dataScope);
    }

    /// <summary>查询部门树结构信息（对应 selectDeptTreeList）。</summary>
    public static async Task<List<TreeSelect>> SelectDeptTreeListAsync(SysDept dept, SysUser loginUser)
    {
        var depts = await SelectDeptListAsync(dept, loginUser);
        return BuildDeptTreeSelect(depts);
    }

    /// <summary>构建前端所需要树结构（对应 buildDeptTree）。</summary>
    public static List<SysDept> BuildDeptTree(List<SysDept> depts)
    {
        var exists = depts.Select(d => d.DeptId).ToHashSet();
        var result = new List<SysDept>();
        foreach (var dept in depts)
        {
            if (exists.Contains(dept.ParentId)) continue;
            RecursionDept(depts, dept);
            result.Add(dept);
        }
        return result.Count == 0 ? depts : result;
    }

    /// <summary>构建前端所需要下拉树结构（对应 buildDeptTreeSelect）。</summary>
    public static List<TreeSelect> BuildDeptTreeSelect(List<SysDept> depts) => DeptsToTreeSelect(BuildDeptTree(depts));

    private static List<TreeSelect> DeptsToTreeSelect(List<SysDept> depts)
    {
        var result = new List<TreeSelect>();
        foreach (var dept in depts)
        {
            var children = dept.Children is { Count: > 0 } ? DeptsToTreeSelect(dept.Children) : null;
            result.Add(new TreeSelect { Id = dept.DeptId, Label = dept.DeptName, Children = children });
        }
        return result;
    }

    private static void RecursionDept(List<SysDept> list, SysDept node)
    {
        var children = list.Where(d => d.ParentId == node.DeptId).ToList();
        node.Children = children;
        foreach (var child in children)
        {
            if (list.Any(d => d.ParentId == child.DeptId)) RecursionDept(list, child);
        }
    }

    /// <summary>根据角色ID查询部门树信息（对应 selectDeptListByRoleId）。</summary>
    public static async Task<List<long>> SelectDeptListByRoleIdAsync(long roleId)
    {
        var role = await RoleRepository.SelectRoleByIdAsync(roleId);
        var deptCheckStrictly = role is not null && role.DeptCheckStrictly;
        return await DeptRepository.SelectDeptListByRoleIdAsync(roleId, deptCheckStrictly);
    }

    /// <summary>根据部门ID查询信息（对应 selectDeptById）。</summary>
    public static Task<SysDept?> SelectDeptByIdAsync(long deptId) => DeptRepository.SelectDeptByIdAsync(deptId);

    /// <summary>根据ID查询所有子部门数量（对应 selectNormalChildrenDeptById）。</summary>
    public static async Task<int> SelectNormalChildrenDeptByIdAsync(long deptId) =>
        (int)await DeptRepository.SelectNormalChildrenDeptByIdAsync(deptId);

    /// <summary>是否存在子节点（对应 hasChildByDeptId）。</summary>
    public static Task<bool> HasChildByDeptIdAsync(long deptId) => DeptRepository.HasChildByDeptIdAsync(deptId);

    /// <summary>查询部门是否存在用户（对应 checkDeptExistUser）。</summary>
    public static Task<bool> CheckDeptExistUserAsync(long deptId) => DeptRepository.CheckDeptExistUserAsync(deptId);

    /// <summary>校验部门名称是否唯一（对应 checkDeptNameUnique）。</summary>
    public static async Task<bool> CheckDeptNameUniqueAsync(SysDept dept)
    {
        var deptId = dept.DeptId == 0 ? -1 : dept.DeptId;
        var info = await DeptRepository.CheckDeptNameUniqueAsync(dept.DeptName, dept.ParentId);
        return info is null || info.DeptId == deptId;
    }

    /// <summary>校验部门是否有数据权限（对应 checkDeptDataScope）。</summary>
    public static async Task CheckDeptDataScopeAsync(long deptId, SysUser loginUser)
    {
        if (loginUser.IsAdmin() || deptId == 0) return;
        var depts = await SelectDeptListAsync(new SysDept { DeptId = deptId }, loginUser);
        if (depts.Count == 0)
        {
            throw new BizException("没有权限访问部门数据！");
        }
    }

    /// <summary>新增保存部门信息（对应 insertDept）。</summary>
    public static async Task<int> InsertDeptAsync(SysDept dept)
    {
        var info = await DeptRepository.SelectDeptByIdAsync(dept.ParentId);
        if (info is null || info.Status != StatusNormal)
        {
            throw new BizException("部门停用，不允许新增");
        }
        dept.Ancestors = info.Ancestors + "," + dept.ParentId;
        return await DeptRepository.InsertDeptAsync(dept);
    }

    /// <summary>修改保存部门信息（对应 updateDept，含子部门祖级更新与上级部门状态联动）。</summary>
    public static async Task<int> UpdateDeptAsync(SysDept dept)
    {
        var newParentDept = await DeptRepository.SelectDeptByIdAsync(dept.ParentId);
        var oldDept = await DeptRepository.SelectDeptByIdAsync(dept.DeptId);
        string? newAncestors = null;
        string? oldAncestors = null;
        if (newParentDept is not null && oldDept is not null)
        {
            newAncestors = newParentDept.Ancestors + "," + newParentDept.DeptId;
            oldAncestors = oldDept.Ancestors ?? "";
            dept.Ancestors = newAncestors;
        }
        return await DeptRepository.UpdateDeptAsync(dept, newAncestors, oldAncestors);
    }

    /// <summary>保存部门排序（对应 updateDeptSort）。</summary>
    public static async Task UpdateDeptSortAsync(List<string> deptIds, List<string> orderNums)
    {
        for (var i = 0; i < deptIds.Count; i++)
        {
            if (!long.TryParse(deptIds[i], out var deptId) ||
                i >= orderNums.Count || !int.TryParse(orderNums[i], out var orderNum))
            {
                throw new BizException("保存排序异常，请联系管理员");
            }
            await DeptRepository.UpdateDeptSortAsync(deptId, orderNum);
        }
    }

    /// <summary>删除部门管理信息（对应 deleteDeptById）。</summary>
    public static Task<int> DeleteDeptByIdAsync(long deptId) => DeptRepository.DeleteDeptByIdAsync(deptId);

    /// <summary>部门字段校验（对应 SysDept 上的 Bean Validation 注解）。</summary>
    public static void ValidateDept(SysDept dept)
    {
        if (string.IsNullOrEmpty(dept.DeptName)) throw new BizException("部门名称不能为空");
        if (dept.DeptName.Length > 30) throw new BizException("部门名称长度不能超过30个字符");
        if ((dept.Phone?.Length ?? 0) > 11) throw new BizException("联系电话长度不能超过11个字符");
        if (!string.IsNullOrEmpty(dept.Email) && !StringUtil.EmailValid(dept.Email))
            throw new BizException("邮箱格式不正确");
        if ((dept.Email?.Length ?? 0) > 50) throw new BizException("邮箱长度不能超过50个字符");
    }
}
