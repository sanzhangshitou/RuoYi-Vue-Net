// 统一响应结构（对应 Go 版 response.Ajax / Java 版 AjaxResult）。
namespace RuoYi.Common;

using System.Text.Json.Serialization;

/// <summary>通用响应：{ code, msg, data, ...扩展字段 }。</summary>
public sealed class AjaxResult
{
    public int Code { get; set; } = 200;
    public string Msg { get; set; } = "操作成功";

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public object? Data { get; set; }

    /// <summary>扩展字段（对应 Java 版 AjaxResult.put），键名保持原样输出。</summary>
    [JsonExtensionData]
    public Dictionary<string, object?> Extra { get; set; } = new();

    public static AjaxResult Success(string msg = "操作成功") => new() { Code = 200, Msg = msg };

    public static AjaxResult SuccessData(object? data) => new() { Code = 200, Msg = "操作成功", Data = data };

    public static AjaxResult SuccessMsgData(string msg, object? data) => new() { Code = 200, Msg = msg, Data = data };

    public static AjaxResult Error(string msg) => new() { Code = 500, Msg = msg };

    public static AjaxResult Error(int code, string msg) => new() { Code = code, Msg = msg };

    public static AjaxResult Warn(string msg) => new() { Code = 601, Msg = msg };

    public AjaxResult With(string key, object? value)
    {
        Extra[key] = value;
        return this;
    }
}

/// <summary>表格分页响应（对应 Java 版 TableDataInfo / Go 版 response.TableData）。</summary>
public sealed class TableData
{
    public long Total { get; set; }
    public object? Rows { get; set; }
    public int Code { get; set; } = 200;
    public string Msg { get; set; } = "查询成功";

    public static TableData Of(object? rows, long total) => new()
    {
        Rows = rows ?? Array.Empty<object>(),
        Total = total
    };
}

/// <summary>业务异常（对应 Java 版 ServiceException / Go 版 exception.BizError）。</summary>
public sealed class BizException : Exception
{
    public int Code { get; }

    public BizException(string message, int code = 500) : base(message)
    {
        Code = code;
    }
}
