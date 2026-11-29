// 数据库实体（对应 Go 版 app/Models/System/models.go / Java 版 domain 实体）。
namespace RuoYi.Models;

using System.Text.Json.Serialization;

/// <summary>基础实体字段（对应 Java 版 BaseEntity）。</summary>
public class BaseEntity
{
    public string? CreateBy { get; set; }
    public DateTime? CreateTime { get; set; }
    public string? UpdateBy { get; set; }
    public DateTime? UpdateTime { get; set; }
    public string? Remark { get; set; }

    /// <summary>附加查询参数（对应 BaseEntity.params，非表字段）。</summary>
    [JsonIgnore]
    public Dictionary<string, object?>? Params { get; set; }
}

public class SysUser : BaseEntity
{
    public long UserId { get; set; }
    public long? DeptId { get; set; }
    public string UserName { get; set; } = "";
    public string? NickName { get; set; }
    public string? UserType { get; set; }
    public string? Email { get; set; }
    public string? Phonenumber { get; set; }
    public string? Sex { get; set; }
    public string? Avatar { get; set; }

    [JsonIgnore]
    public string? Password { get; set; }

    public string? Status { get; set; }
    public string? DelFlag { get; set; }
    public string? LoginIp { get; set; }
    public DateTime? LoginDate { get; set; }
    public DateTime? PwdUpdateDate { get; set; }

    public SysDept? Dept { get; set; }
    public List<SysRole>? Roles { get; set; }
    public List<long>? RoleIds { get; set; }
    public List<long>? PostIds { get; set; }
    public long? RoleId { get; set; }
    public string? PostGroup { get; set; }

    public bool IsAdmin() => UserId == 1;
}

public class SysDept : BaseEntity
{
    public long DeptId { get; set; }
    public long ParentId { get; set; }
    public string? Ancestors { get; set; }
    public string DeptName { get; set; } = "";
    public int OrderNum { get; set; }
    public string? Leader { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Status { get; set; }
    public string? DelFlag { get; set; }

    public string? ParentName { get; set; }
    public List<SysDept>? Children { get; set; }
}

public class SysRole : BaseEntity
{
    public long RoleId { get; set; }
    public string RoleName { get; set; } = "";
    public string RoleKey { get; set; } = "";
    public int RoleSort { get; set; }
    public string? DataScope { get; set; }
    public bool MenuCheckStrictly { get; set; }
    public bool DeptCheckStrictly { get; set; }
    public string? Status { get; set; }
    public string? DelFlag { get; set; }

    public bool Flag { get; set; }
    public List<long>? MenuIds { get; set; }
    public List<long>? DeptIds { get; set; }
    public List<string>? Permissions { get; set; }

    public bool IsAdmin() => RoleId == 1;
}

public class SysMenu : BaseEntity
{
    public long MenuId { get; set; }
    public string MenuName { get; set; } = "";
    public string? ParentName { get; set; }
    public long ParentId { get; set; }
    public int OrderNum { get; set; }
    public string Path { get; set; } = "";
    public string? Component { get; set; }
    public string? Query { get; set; }
    public string? RouteName { get; set; }
    public string? IsFrame { get; set; }
    public string? IsCache { get; set; }
    public string? MenuType { get; set; }
    public string? Visible { get; set; }
    public string? Status { get; set; }
    public string? Perms { get; set; }
    public string? Icon { get; set; }

    public List<SysMenu>? Children { get; set; }
}

public class SysPost : BaseEntity
{
    public long PostId { get; set; }
    public string PostCode { get; set; } = "";
    public string PostName { get; set; } = "";
    public int PostSort { get; set; }
    public string? Status { get; set; }
}

public class SysDictType : BaseEntity
{
    public long DictId { get; set; }
    public string DictName { get; set; } = "";
    public string DictType { get; set; } = "";
    public string? Status { get; set; }
}

public class SysDictData : BaseEntity
{
    public long DictCode { get; set; }
    public int DictSort { get; set; }
    public string DictLabel { get; set; } = "";
    public string DictValue { get; set; } = "";
    public string DictType { get; set; } = "";
    public string? CssClass { get; set; }
    public string? ListClass { get; set; }
    public string? IsDefault { get; set; }
    public string? Status { get; set; }
}

public class SysConfig : BaseEntity
{
    public long ConfigId { get; set; }
    public string ConfigName { get; set; } = "";
    public string ConfigKey { get; set; } = "";
    public string ConfigValue { get; set; } = "";
    public string? ConfigType { get; set; }
}

public class SysNotice
{
    public long NoticeId { get; set; }
    public string NoticeTitle { get; set; } = "";
    public string? NoticeType { get; set; }
    public string? NoticeContent { get; set; }
    public string? Status { get; set; }

    public long? ReadCount { get; set; }
    public long? UnReadCount { get; set; }
    public bool IsRead { get; set; }

    public string? CreateBy { get; set; }
    public DateTime? CreateTime { get; set; }
    public string? UpdateBy { get; set; }
    public DateTime? UpdateTime { get; set; }
    public string? Remark { get; set; }
}

public class SysNoticeRead
{
    public long ReadId { get; set; }
    public long NoticeId { get; set; }
    public long UserId { get; set; }
    public DateTime ReadTime { get; set; }
}

public class SysOperLog
{
    public long OperId { get; set; }
    public string? Title { get; set; }
    public int BusinessType { get; set; }
    public string? Method { get; set; }
    public string? RequestMethod { get; set; }
    public int OperatorType { get; set; }
    public string? OperName { get; set; }
    public string? DeptName { get; set; }
    public string? OperUrl { get; set; }
    public string? OperIp { get; set; }
    public string? OperLocation { get; set; }
    public string? OperParam { get; set; }
    public string? JsonResult { get; set; }
    public int? Status { get; set; }
    public string? ErrorMsg { get; set; }
    public DateTime? OperTime { get; set; }
    public long CostTime { get; set; }
}

public class SysLogininfor
{
    public long InfoId { get; set; }
    public string? UserName { get; set; }
    public string? Ipaddr { get; set; }
    public string? LoginLocation { get; set; }
    public string? Browser { get; set; }
    public string? Os { get; set; }
    public string? Status { get; set; }
    public string? Msg { get; set; }
    public DateTime? LoginTime { get; set; }
}
