// Excel 导入导出（对应 Java 版 ExcelUtil + @Excel 注解，基于 ClosedXML）。
namespace RuoYi.Infrastructure;

using System.Reflection;
using ClosedXML.Excel;

/// <summary>导出列声明（对应 @Excel(name = "...")，Order 控制列顺序）。</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ExcelColumnAttribute : Attribute
{
    public string Name { get; }
    public int Order { get; }

    public ExcelColumnAttribute(string name, int order = 0)
    {
        Name = name;
        Order = order;
    }
}

public static class ExcelHelper
{
    private const string DateTimeLayout = "yyyy-MM-dd HH:mm:ss";
    private const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private sealed record Column(PropertyInfo Property, string Name);

    private static List<Column> Columns<T>()
    {
        return typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => new { Prop = p, Attr = p.GetCustomAttribute<ExcelColumnAttribute>() })
            .Where(x => x.Attr is not null)
            .OrderBy(x => x.Attr!.Order)
            .Select(x => new Column(x.Prop, x.Attr!.Name))
            .ToList();
    }

    /// <summary>导出为 xlsx 字节（对应 ExcelUtil.exportExcel）。</summary>
    public static byte[] Export<T>(IEnumerable<T> rows, string sheetName)
    {
        var columns = Columns<T>();
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add(string.IsNullOrEmpty(sheetName) ? "Sheet1" : sheetName);

        for (var i = 0; i < columns.Count; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = columns[i].Name;
            cell.Style.Font.Bold = true;
        }

        var rowIndex = 2;
        foreach (var item in rows)
        {
            for (var i = 0; i < columns.Count; i++)
            {
                SetCellValue(ws.Cell(rowIndex, i + 1), columns[i].Property.GetValue(item));
            }
            rowIndex++;
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>导出并返回文件结果（控制器直接 return）。</summary>
    public static Microsoft.AspNetCore.Mvc.FileContentResult ExportFile<T>(IEnumerable<T> rows, string sheetName, string fileName)
    {
        var bytes = Export(rows, sheetName);
        return new Microsoft.AspNetCore.Mvc.FileContentResult(bytes, ContentType) { FileDownloadName = fileName + ".xlsx" };
    }

    /// <summary>导入 Excel（按表头列名与 ExcelColumn.Name 匹配）。</summary>
    public static List<T> Import<T>(Stream stream, string sheetName) where T : new()
    {
        var columns = Columns<T>();
        var byName = columns.ToDictionary(c => c.Name, c => c.Property);
        var result = new List<T>();

        using var wb = new ClosedXML.Excel.XLWorkbook(stream);
        var ws = wb.Worksheet(sheetName);
        if (ws is null) throw new Common.BizException("导入数据为空");

        var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
        var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
        if (lastRow < 1) throw new Common.BizException("导入数据为空");

        var headerMap = new Dictionary<int, PropertyInfo>();
        for (var c = 1; c <= lastCol; c++)
        {
            var name = ws.Cell(1, c).GetString().Trim();
            if (byName.TryGetValue(name, out var prop)) headerMap[c] = prop;
        }

        for (var r = 2; r <= lastRow; r++)
        {
            var item = new T();
            var hasValue = false;
            foreach (var (c, prop) in headerMap)
            {
                var text = ws.Cell(r, c).GetFormattedString();
                if (string.IsNullOrWhiteSpace(text)) continue;
                hasValue = true;
                SetPropertyValue(item, prop, text.Trim());
            }
            if (hasValue) result.Add(item);
        }
        return result;
    }

    private static void SetCellValue(IXLCell cell, object? value)
    {
        switch (value)
        {
            case null:
                cell.Value = "";
                break;
            case DateTime dt:
                cell.Value = dt.ToString(DateTimeLayout);
                break;
            case string s:
                cell.Value = s;
                break;
            case bool b:
                cell.Value = b;
                break;
            case int or long or short or byte:
                cell.Value = Convert.ToInt64(value);
                break;
            case float or double or decimal:
                cell.Value = Convert.ToDouble(value);
                break;
            default:
                cell.Value = value.ToString();
                break;
        }
    }

    private static void SetPropertyValue(object target, PropertyInfo prop, string text)
    {
        try
        {
            var type = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            if (type == typeof(string)) prop.SetValue(target, text);
            else if (type == typeof(int)) prop.SetValue(target, int.Parse(text));
            else if (type == typeof(long)) prop.SetValue(target, long.Parse(text));
            else if (type == typeof(double)) prop.SetValue(target, double.Parse(text));
            else if (type == typeof(decimal)) prop.SetValue(target, decimal.Parse(text));
            else if (type == typeof(DateTime)) prop.SetValue(target, DateTime.Parse(text));
            else if (type == typeof(bool)) prop.SetValue(target, text is "1" or "true" or "是");
        }
        catch
        {
            // 单列转换失败忽略，保持与 Java 导入宽松策略一致
        }
    }
}
