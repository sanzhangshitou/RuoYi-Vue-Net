// 用户仓储（对应 Java 版 SysUserMapper / Go 版 UserRepo）。
namespace RuoYi.Repositories;

using RuoYi.Infrastructure;
using RuoYi.Models;

public static partial class UserRepository
{
    private const string SelectUserVo = """
        select u.user_id, u.dept_id, u.user_name, u.nick_name, u.email, u.avatar, u.phonenumber, u.password,
               u.sex, u.status, u.del_flag, u.login_ip, u.login_date, u.pwd_update_date,
               u.create_by, u.create_time, u.update_by, u.update_time, u.remark,
               d.parent_id, d.ancestors, d.dept_name, d.order_num, d.leader, d.status as dept_status,
               r.role_id, r.role_name, r.role_key, r.role_sort, r.data_scope, r.status as role_status
        from sys_user u
        left join sys_dept d on u.dept_id = d.dept_id
        left join sys_user_role ur on u.user_id = ur.user_id
        left join sys_role r on r.role_id = ur.role_id
        """;

    internal sealed class UserJoinRow
    {
        public long UserId { get; set; }
        public long? DeptId { get; set; }
        public string? UserName { get; set; }
        public string? NickName { get; set; }
        public string? Email { get; set; }
        public string? Avatar { get; set; }
        public string? Phonenumber { get; set; }
        public string? Password { get; set; }
        public string? Sex { get; set; }
        public string? Status { get; set; }
        public string? DelFlag { get; set; }
        public string? LoginIp { get; set; }
        public DateTime? LoginDate { get; set; }
        public DateTime? PwdUpdateDate { get; set; }
        public string? CreateBy { get; set; }
        public DateTime? CreateTime { get; set; }
        public string? UpdateBy { get; set; }
        public DateTime? UpdateTime { get; set; }
        public string? Remark { get; set; }

        public long? ParentId { get; set; }
        public string? Ancestors { get; set; }
        public string? DeptName { get; set; }
        public int? OrderNum { get; set; }
        public string? Leader { get; set; }
        public string? DeptStatus { get; set; }

        public long? RoleId { get; set; }
        public string? RoleName { get; set; }
        public string? RoleKey { get; set; }
        public int? RoleSort { get; set; }
        public string? DataScope { get; set; }
        public string? RoleStatus { get; set; }
    }

    private static SysUser? RowsToUser(List<UserJoinRow> rows)
    {
        if (rows.Count == 0) return null;
        var first = rows[0];
        var user = new SysUser
        {
            UserId = first.UserId,
            DeptId = first.DeptId,
            UserName = first.UserName ?? "",
            NickName = first.NickName,
            UserType = "00",
            Email = first.Email,
            Avatar = first.Avatar,
            Phonenumber = first.Phonenumber,
            Password = first.Password,
            Sex = first.Sex,
            Status = first.Status,
            DelFlag = first.DelFlag,
            LoginIp = first.LoginIp,
            LoginDate = first.LoginDate,
            PwdUpdateDate = first.PwdUpdateDate,
            CreateBy = first.CreateBy,
            CreateTime = first.CreateTime,
            UpdateBy = first.UpdateBy,
            UpdateTime = first.UpdateTime,
            Remark = first.Remark
        };
        if (first.DeptId is not null)
        {
            user.Dept = new SysDept
            {
                DeptId = first.DeptId.Value,
                ParentId = first.ParentId ?? 0,
                Ancestors = first.Ancestors,
                DeptName = first.DeptName ?? "",
                OrderNum = first.OrderNum ?? 0,
                Leader = first.Leader,
                Status = first.DeptStatus
            };
        }

        var seen = new HashSet<long>();
        foreach (var row in rows)
        {
            if (row.RoleId is null || !seen.Add(row.RoleId.Value)) continue;
            user.Roles ??= new List<SysRole>();
            user.Roles.Add(new SysRole
            {
                RoleId = row.RoleId.Value,
                RoleName = row.RoleName ?? "",
                RoleKey = row.RoleKey ?? "",
                RoleSort = row.RoleSort ?? 0,
                DataScope = row.DataScope,
                Status = row.RoleStatus
            });
        }
        return user;
    }

    /// <summary>根据用户名查询用户（含部门与角色）。</summary>
    public static async Task<SysUser?> SelectUserByUserNameAsync(string userName)
    {
        var rows = await Db.QueryAsync<UserJoinRow>(
            SelectUserVo + " where u.user_name = @userName and u.del_flag = '0'", new { userName });
        return RowsToUser(rows);
    }

    /// <summary>根据用户ID查询用户（含部门与角色）。</summary>
    public static async Task<SysUser?> SelectUserByIdAsync(long userId)
    {
        var rows = await Db.QueryAsync<UserJoinRow>(SelectUserVo + " where u.user_id = @userId", new { userId });
        return RowsToUser(rows);
    }

    public static Task<int> UpdateLoginInfoAsync(long userId, string ip, DateTime loginDate) =>
        Db.ExecuteAsync("update sys_user set login_ip = @ip, login_date = @loginDate where user_id = @userId",
            new { ip, loginDate, userId });

    public static Task<int> UpdatePwdUpdateDateAsync(long userId, DateTime time) =>
        Db.ExecuteAsync("update sys_user set pwd_update_date = @time where user_id = @userId", new { time, userId });

    /// <summary>注册用户（对应 SysUserServiceImpl.registerUser）。</summary>
    public static async Task<bool> RegisterUserAsync(SysUser user)
    {
        var rows = await Db.ExecuteAsync("""
            insert into sys_user (user_name, nick_name, password, status, del_flag, create_by, create_time, pwd_update_date, remark)
            values (@UserName, @NickName, @Password, '0', '0', @UserName, now(), @PwdUpdateDate, @Remark)
            """, new
        {
            user.UserName,
            user.NickName,
            user.Password,
            user.PwdUpdateDate,
            user.Remark
        });
        return rows > 0;
    }

    public static async Task<int> UpdateUserProfileAsync(SysUser user) =>
        await Db.ExecuteAsync(
            "update sys_user set nick_name = @NickName, email = @Email, phonenumber = @Phonenumber, sex = @Sex, update_time = now() where user_id = @UserId",
            new { user.NickName, user.Email, user.Phonenumber, user.Sex, user.UserId });

    public static async Task<int> UpdateUserAvatarAsync(long userId, string avatar) =>
        await Db.ExecuteAsync("update sys_user set avatar = @avatar where user_id = @userId", new { avatar, userId });
}
