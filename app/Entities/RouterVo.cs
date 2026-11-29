// 视图对象（对应 Java 版 domain/vo / Go 版 Entities）。
namespace RuoYi.Entities;

using System.Text.Json.Serialization;

/// <summary>前端路由（对应 RouterVo）。</summary>
public sealed class RouterVo
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public bool Hidden { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Redirect { get; set; }

    public string Component { get; set; } = "";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Query { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AlwaysShow { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MetaVo? Meta { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<RouterVo>? Children { get; set; }
}

/// <summary>路由显示信息（对应 MetaVo）。</summary>
public sealed class MetaVo
{
    public string Title { get; set; } = "";
    public string? Icon { get; set; }
    public bool NoCache { get; set; }

    /// <summary>内链地址（仅 http(s) 地址才赋值）。</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Link { get; set; }

    public static MetaVo Of(string title, string? icon, bool noCache = false, string? link = null)
    {
        var meta = new MetaVo { Title = title, Icon = icon, NoCache = noCache };
        if (IsHttp(link)) meta.Link = link;
        return meta;
    }

    public static bool IsHttp(string? link) =>
        !string.IsNullOrEmpty(link) && (link.StartsWith("http://") || link.StartsWith("https://"));
}

/// <summary>下拉树结构（对应 TreeSelect）。</summary>
public sealed class TreeSelect
{
    public long Id { get; set; }
    public string Label { get; set; } = "";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<TreeSelect>? Children { get; set; }
}

/// <summary>路由构建常量（对应 UserConstants）。</summary>
public static class RouterConstants
{
    public const long MenuRootId = 0;
    public const string TypeDir = "M";
    public const string TypeMenu = "C";
    public const string TypeButton = "F";
    public const string YesFrame = "0";
    public const string NoFrame = "1";
    public const string Layout = "Layout";
    public const string ParentView = "ParentView";
    public const string InnerLink = "InnerLink";

    public static string Capitalize(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
