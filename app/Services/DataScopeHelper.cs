// 数据权限（对应 Java 版 DataScopeAspect / Go 版 Services/System/helper.go）。
namespace RuoYi.Services;

using System.Text;
using RuoYi.Models;

public static class DataScopeHelper
{
    public const string All = "1";
    public const string Custom = "2";
    public const string Dept = "3";
    public const string DeptAndChild = "4";
    public const string Self = "5";

    public const string RoleStatusNormal = "0";
    public const string RoleStatusDisable = "1";

    /// <summary>构建数据权限 SQL 片段（超级管理员返回空串）。</summary>
    public static string BuildDataScope(SysUser? loginUser, string deptAlias, string userAlias)
    {
        if (loginUser is null || loginUser.IsAdmin()) return "";
        return Filter(loginUser, userAlias, deptAlias, "user_id", "dept_id");
    }

    /// <summary>数据范围过滤（完整翻译 DataScopeAspect.dataScopeFilter）。</summary>
    public static string Filter(SysUser user, string userAlias, string deptAlias, string userField, string deptField)
    {
        var sb = new StringBuilder();
        var conditions = new HashSet<string>();
        var customRoleIds = new List<long>();

        if (user.Roles is not null)
        {
            foreach (var role in user.Roles)
            {
                if (role.DataScope == Custom && role.Status == RoleStatusNormal)
                {
                    customRoleIds.Add(role.RoleId);
                }
            }
        }

        var breakAll = false;
        if (user.Roles is not null)
        {
            foreach (var role in user.Roles)
            {
                var dataScope = role.DataScope ?? "";
                if (conditions.Contains(dataScope) || role.Status == RoleStatusDisable) continue;

                switch (dataScope)
                {
                    case All:
                        sb.Clear();
                        conditions.Add(All);
                        breakAll = true;
                        break;
                    case Custom:
                        if (customRoleIds.Count > 1)
                        {
                            sb.Append($" OR {deptAlias}.{deptField} IN ( SELECT dept_id FROM sys_role_dept WHERE role_id in ({string.Join(",", customRoleIds)}) ) ");
                        }
                        else
                        {
                            sb.Append($" OR {deptAlias}.{deptField} IN ( SELECT dept_id FROM sys_role_dept WHERE role_id = {role.RoleId} ) ");
                        }
                        break;
                    case Dept:
                        sb.Append($" OR {deptAlias}.{deptField} = {user.DeptId ?? 0} ");
                        break;
                    case DeptAndChild:
                        sb.Append($" OR {deptAlias}.{deptField} IN ( SELECT dept_id FROM sys_dept WHERE dept_id = {user.DeptId ?? 0} or find_in_set( {user.DeptId ?? 0} , ancestors ) )");
                        break;
                    case Self:
                        if (!string.IsNullOrEmpty(userAlias))
                        {
                            sb.Append($" OR {userAlias}.{userField} = {user.UserId} ");
                        }
                        else
                        {
                            sb.Append($" OR {deptAlias}.{deptField} = 0 ");
                        }
                        break;
                }

                if (breakAll) break;
                conditions.Add(dataScope);
            }
        }

        if (conditions.Count == 0)
        {
            sb.Append($" OR {deptAlias}.{deptField} = 0 ");
        }

        var sql = sb.ToString();
        return sql.Length > 0 ? " AND (" + sql[4..] + ")" : "";
    }
}
