// 路由注解（对应 Go 版 middleware.HasPermi / middleware.Log / middleware.RepeatSubmit）。
namespace RuoYi.Attributes;

/// <summary>权限校验（对应 @PreAuthorize("@ss.hasPermi('x')")，多个权限任意命中即可）。</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public sealed class RequiresPermissionAttribute : Attribute
{
    public string[] Permissions { get; }

    public RequiresPermissionAttribute(params string[] permissions)
    {
        Permissions = permissions;
    }
}

/// <summary>操作日志（对应 @Log(title, businessType)）。</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class OperLogAttribute : Attribute
{
    public string Title { get; }
    public int BusinessType { get; }

    public OperLogAttribute(string title, int businessType = BusinessTypes.Other)
    {
        Title = title;
        BusinessType = businessType;
    }
}

/// <summary>防重复提交（对应 @RepeatSubmit，默认 5000ms）。</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RepeatSubmitAttribute : Attribute
{
    public int IntervalMs { get; }

    public RepeatSubmitAttribute(int intervalMs = 5000)
    {
        IntervalMs = intervalMs > 0 ? intervalMs : 5000;
    }
}

/// <summary>业务操作类型（对应 Java 版 BusinessType / Go 版 middleware.Biz*）。</summary>
public static class BusinessTypes
{
    public const int Other = 0;
    public const int Insert = 1;
    public const int Update = 2;
    public const int Delete = 3;
    public const int Grant = 4;
    public const int Export = 5;
    public const int Import = 6;
    public const int ForceLogout = 7;
    public const int Clean = 8;
}
