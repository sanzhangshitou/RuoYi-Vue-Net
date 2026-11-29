// 部门仓储（对应 Go 版 app/Repositories/System/dept_repository.go）。
namespace RuoYi.Repositories;

using Dapper;
using MySqlConnector;
using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class DeptRepository
{
    private const string SelectDeptVo = """
        select d.dept_id, d.parent_id, d.ancestors, d.dept_name, d.order_num, d.leader, d.phone, d.email, d.status, d.del_flag, d.create_by, d.create_time
        from sys_dept d
        """;

    /// <summary>根据条件查询部门列表（对应 selectDeptList，不启用分页）。</summary>
    public static async Task<List<SysDept>> SelectDeptListAsync(SysDept q, string dataScope)
    {
        var sql = SelectDeptVo + " where d.del_flag = '0'";
        var dp = new DynamicParameters();
        if (q.DeptId != 0)
        {
            sql += " and dept_id = @deptId";
            dp.Add("deptId", q.DeptId);
        }
        if (q.ParentId != 0)
        {
            sql += " and parent_id = @parentId";
            dp.Add("parentId", q.ParentId);
        }
        if (!string.IsNullOrEmpty(q.DeptName))
        {
            sql += " and dept_name like concat('%', @deptName, '%')";
            dp.Add("deptName", q.DeptName);
        }
        if (!string.IsNullOrEmpty(q.Status))
        {
            sql += " and status = @status";
            dp.Add("status", q.Status);
        }
        sql += dataScope;
        sql += " order by d.parent_id, d.order_num";
        return await Db.QueryAsync<SysDept>(sql, dp);
    }

    /// <summary>根据角色ID查询部门（对应 selectDeptListByRoleId）。</summary>
    public static async Task<List<long>> SelectDeptListByRoleIdAsync(long roleId, bool deptCheckStrictly)
    {
        var sql = """
            select d.dept_id
            from sys_dept d
            left join sys_role_dept rd on d.dept_id = rd.dept_id
            where rd.role_id = @roleId
            """;
        var dp = new DynamicParameters();
        dp.Add("roleId", roleId);
        if (deptCheckStrictly)
        {
            sql += " and d.dept_id not in (select d.parent_id from sys_dept d inner join sys_role_dept rd on d.dept_id = rd.dept_id and rd.role_id = @roleId)";
        }
        sql += " order by d.parent_id, d.order_num";
        return await Db.QueryAsync<long>(sql, dp);
    }

    /// <summary>根据部门ID查询部门（对应 selectDeptById，含上级部门名称）。</summary>
    public static Task<SysDept?> SelectDeptByIdAsync(long deptId) =>
        Db.FirstAsync<SysDept>("""
            select d.dept_id, d.parent_id, d.ancestors, d.dept_name, d.order_num, d.leader, d.phone, d.email, d.status,
                   (select dept_name from sys_dept where dept_id = d.parent_id) parent_name
            from sys_dept d
            where d.dept_id = @deptId
            """, new { deptId });

    /// <summary>查询部门是否存在用户（对应 checkDeptExistUser）。</summary>
    public static async Task<bool> CheckDeptExistUserAsync(long deptId) =>
        await Db.ScalarLongAsync("select count(1) from sys_user where dept_id = @deptId and del_flag = '0'",
            new { deptId }) > 0;

    /// <summary>是否存在子节点（对应 hasChildByDeptId）。</summary>
    public static async Task<bool> HasChildByDeptIdAsync(long deptId) =>
        await Db.ScalarLongAsync("select count(1) from sys_dept where del_flag = '0' and parent_id = @deptId",
            new { deptId }) > 0;

    /// <summary>根据ID查询所有子部门（对应 selectChildrenDeptById）。</summary>
    public static Task<List<SysDept>> SelectChildrenDeptByIdAsync(long deptId) =>
        Db.QueryAsync<SysDept>("select * from sys_dept where find_in_set(@deptId, ancestors)", new { deptId });

    /// <summary>根据ID查询所有正常状态的子部门数量（对应 selectNormalChildrenDeptById）。</summary>
    public static Task<long> SelectNormalChildrenDeptByIdAsync(long deptId) =>
        Db.ScalarLongAsync(
            "select count(*) from sys_dept where status = 0 and del_flag = '0' and find_in_set(@deptId, ancestors)",
            new { deptId });

    /// <summary>校验部门名称是否唯一（对应 checkDeptNameUnique）。</summary>
    public static Task<SysDept?> CheckDeptNameUniqueAsync(string deptName, long parentId) =>
        Db.FirstAsync<SysDept>(
            SelectDeptVo + " where dept_name = @deptName and parent_id = @parentId and del_flag = '0' limit 1",
            new { deptName, parentId });

    /// <summary>新增部门（对应 insertDept，动态列插入）。</summary>
    public static Task<int> InsertDeptAsync(SysDept dept)
    {
        var cols = new List<string>();
        var vals = new List<string>();
        var dp = new DynamicParameters();
        if (dept.DeptId != 0)
        {
            cols.Add("dept_id");
            vals.Add("@DeptId");
            dp.Add("DeptId", dept.DeptId);
        }
        if (dept.ParentId != 0)
        {
            cols.Add("parent_id");
            vals.Add("@ParentId");
            dp.Add("ParentId", dept.ParentId);
        }
        if (!string.IsNullOrEmpty(dept.DeptName))
        {
            cols.Add("dept_name");
            vals.Add("@DeptName");
            dp.Add("DeptName", dept.DeptName);
        }
        if (!string.IsNullOrEmpty(dept.Ancestors))
        {
            cols.Add("ancestors");
            vals.Add("@Ancestors");
            dp.Add("Ancestors", dept.Ancestors);
        }
        cols.Add("order_num");
        vals.Add("@OrderNum");
        dp.Add("OrderNum", dept.OrderNum);
        if (!string.IsNullOrEmpty(dept.Leader))
        {
            cols.Add("leader");
            vals.Add("@Leader");
            dp.Add("Leader", dept.Leader);
        }
        if (!string.IsNullOrEmpty(dept.Phone))
        {
            cols.Add("phone");
            vals.Add("@Phone");
            dp.Add("Phone", dept.Phone);
        }
        if (!string.IsNullOrEmpty(dept.Email))
        {
            cols.Add("email");
            vals.Add("@Email");
            dp.Add("Email", dept.Email);
        }
        cols.Add("status");
        vals.Add("@Status");
        dp.Add("Status", dept.Status);
        if (!string.IsNullOrEmpty(dept.CreateBy))
        {
            cols.Add("create_by");
            vals.Add("@CreateBy");
            dp.Add("CreateBy", dept.CreateBy);
        }
        cols.Add("create_time");
        vals.Add("sysdate()");

        var sql = "insert into sys_dept(" + string.Join(", ", cols) + ") values (" + string.Join(", ", vals) + ")";
        return Db.ExecuteAsync(sql, dp);
    }

    /// <summary>修改部门（对应 updateDept，含子部门祖级更新与上级部门状态联动，事务）。</summary>
    public static async Task<int> UpdateDeptAsync(SysDept dept, string? newAncestors, string? oldAncestors)
    {
        using var conn = Db.Open();
        using var tx = conn.BeginTransaction();
        try
        {
            if (newAncestors is not null && oldAncestors is not null)
            {
                var children = (await conn.QueryAsync<SysDept>(
                    "select * from sys_dept where find_in_set(@deptId, ancestors)",
                    new { deptId = dept.DeptId }, tx)).ToList();
                foreach (var child in children)
                {
                    child.Ancestors = ReplaceFirst(child.Ancestors ?? "", oldAncestors, newAncestors);
                    await conn.ExecuteAsync("update sys_dept set ancestors = @Ancestors where dept_id = @DeptId",
                        new { child.Ancestors, child.DeptId }, tx);
                }
            }

            var (sql, dp) = BuildDeptUpdate(dept);
            var rows = await conn.ExecuteAsync(sql, dp, tx);

            if (dept.Status == "0" && !string.IsNullOrEmpty(dept.Ancestors) && dept.Ancestors != "0")
            {
                var deptIds = dept.Ancestors.Split(',')
                    .Select(s => long.TryParse(s.Trim(), out var id) ? id : 0)
                    .Where(id => id > 0)
                    .ToList();
                if (deptIds.Count > 0)
                {
                    await conn.ExecuteAsync("update sys_dept set status = '0' where dept_id in @deptIds",
                        new { deptIds }, tx);
                }
            }

            tx.Commit();
            return rows;
        }
        catch
        {
            tx.Rollback();
            throw;
        }
    }

    /// <summary>保存部门排序（对应 updateDeptSort）。</summary>
    public static Task<int> UpdateDeptSortAsync(long deptId, int orderNum) =>
        Db.ExecuteAsync("update sys_dept set order_num = @orderNum where dept_id = @deptId", new { orderNum, deptId });

    /// <summary>根据部门ID删除部门（对应 deleteDeptById，逻辑删除）。</summary>
    public static Task<int> DeleteDeptByIdAsync(long deptId) =>
        Db.ExecuteAsync("update sys_dept set del_flag = '2' where dept_id = @deptId", new { deptId });

    private static (string Sql, DynamicParameters Param) BuildDeptUpdate(SysDept dept)
    {
        var sets = new List<string>();
        var dp = new DynamicParameters();
        if (dept.ParentId != 0)
        {
            sets.Add("parent_id = @ParentId");
            dp.Add("ParentId", dept.ParentId);
        }
        if (!string.IsNullOrEmpty(dept.DeptName))
        {
            sets.Add("dept_name = @DeptName");
            dp.Add("DeptName", dept.DeptName);
        }
        if (!string.IsNullOrEmpty(dept.Ancestors))
        {
            sets.Add("ancestors = @Ancestors");
            dp.Add("Ancestors", dept.Ancestors);
        }
        sets.Add("order_num = @OrderNum");
        dp.Add("OrderNum", dept.OrderNum);
        sets.Add("leader = @Leader");
        dp.Add("Leader", dept.Leader);
        sets.Add("phone = @Phone");
        dp.Add("Phone", dept.Phone);
        sets.Add("email = @Email");
        dp.Add("Email", dept.Email);
        if (!string.IsNullOrEmpty(dept.Status))
        {
            sets.Add("status = @Status");
            dp.Add("Status", dept.Status);
        }
        if (!string.IsNullOrEmpty(dept.UpdateBy))
        {
            sets.Add("update_by = @UpdateBy");
            dp.Add("UpdateBy", dept.UpdateBy);
        }
        sets.Add("update_time = sysdate()");
        dp.Add("DeptId", dept.DeptId);
        return ("update sys_dept set " + string.Join(", ", sets) + " where dept_id = @DeptId", dp);
    }

    private static string ReplaceFirst(string source, string oldValue, string newValue)
    {
        var index = source.IndexOf(oldValue, StringComparison.Ordinal);
        return index < 0 ? source : source[..index] + newValue + source[(index + oldValue.Length)..];
    }
}
