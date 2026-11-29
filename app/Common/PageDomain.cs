// 分页参数（对应 Go 版 page.Domain / Java 版 PageDomain + BaseController.startPage）。
namespace RuoYi.Common;

public sealed class PageDomain
{
    /// <summary>当前页码（0 表示不传分页参数）。</summary>
    public int PageNum { get; init; }

    public int PageSize { get; init; } = 10;

    /// <summary>排序列（前端驼峰，如 userId）。</summary>
    public string? OrderByColumn { get; init; }

    /// <summary>asc / desc。</summary>
    public string IsAsc { get; init; } = "asc";

    /// <summary>是否请求了分页（pageNum &gt; 0）。</summary>
    public bool HasPage => PageNum > 0;

    public int Offset() => (Math.Max(PageNum, 1) - 1) * Math.Max(PageSize, 1);

    public int Limit() => Math.Max(PageSize, 1);

    /// <summary>生成安全的 ORDER BY 子句（空串表示不排序）。</summary>
    public string OrderBy()
    {
        if (string.IsNullOrWhiteSpace(OrderByColumn)) return "";
        var col = ToUnderScoreCase(OrderByColumn.Trim());
        if (!IsSafeColumn(col)) return "";
        var dir = IsAsc.Equals("desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
        return $"{col} {dir}";
    }

    public static PageDomain From(HttpContext ctx)
    {
        var q = ctx.Request.Query;
        var pageNum = ParseInt(q["pageNum"]);
        var pageSize = ParseInt(q["pageSize"]);
        var isAsc = q["isAsc"].ToString();
        isAsc = isAsc switch
        {
            "ascending" => "asc",
            "descending" => "desc",
            _ => isAsc
        };
        return new PageDomain
        {
            PageNum = pageNum ?? 0,
            PageSize = pageSize is > 0 ? pageSize.Value : 10,
            OrderByColumn = q["orderByColumn"].ToString(),
            IsAsc = string.IsNullOrWhiteSpace(isAsc) ? "asc" : isAsc
        };
    }

    private static int? ParseInt(string? s) => int.TryParse(s, out var n) ? n : null;

    private static string ToUnderScoreCase(string s)
    {
        var sb = new System.Text.StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (c >= 'A' && c <= 'Z')
            {
                if (i > 0) sb.Append('_');
                sb.Append((char)(c + ('a' - 'A')));
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    private static bool IsSafeColumn(string s)
    {
        if (s.Length == 0) return false;
        foreach (var c in s)
        {
            if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_')) return false;
        }
        return true;
    }
}
