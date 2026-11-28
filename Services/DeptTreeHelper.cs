// 部门树构建（供用户/角色/部门模块复用，对应 Java 版 TreeSelect 构建）。
namespace RuoYi.Services;

using RuoYi.Entities;
using RuoYi.Models;

public static class DeptTreeHelper
{
    /// <summary>构建部门树（根节点 parentId = 0）。</summary>
    public static List<SysDept> BuildTree(List<SysDept> depts) => BuildTree(depts, 0);

    public static List<SysDept> BuildTree(List<SysDept> depts, long parentId)
    {
        var result = new List<SysDept>();
        foreach (var dept in depts.Where(d => d.ParentId == parentId))
        {
            dept.Children = BuildTree(depts, dept.DeptId);
            result.Add(dept);
        }
        return result;
    }

    /// <summary>构建下拉树（对应 TreeSelect）。</summary>
    public static List<TreeSelect> BuildTreeSelect(List<SysDept> depts) => BuildTreeSelect(depts, 0);

    public static List<TreeSelect> BuildTreeSelect(List<SysDept> depts, long parentId)
    {
        var result = new List<TreeSelect>();
        foreach (var dept in depts.Where(d => d.ParentId == parentId))
        {
            var node = new TreeSelect { Id = dept.DeptId, Label = dept.DeptName };
            var children = BuildTreeSelect(depts, dept.DeptId);
            if (children.Count > 0) node.Children = children;
            result.Add(node);
        }
        return result;
    }
}
