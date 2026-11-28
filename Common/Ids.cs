// ID / 时间工具（对应 Go 版 Support/identity）。
namespace RuoYi.Common;

public static class Ids
{
    /// <summary>生成 UUID（对应 IdUtils.fastSimpleUUID，带连字符）。</summary>
    public static string NewUuid() => Guid.NewGuid().ToString();

    /// <summary>生成序列号：毫秒时间戳 + 4 位随机数（对应 IdUtils / SeqId）。</summary>
    public static string SeqId()
    {
        var ms = DateTimeOffset.Now.ToUnixTimeMilliseconds();
        var rand = Random.Shared.Next(0, 10000);
        return $"{ms}{rand:D4}";
    }

    public static DateTime NowTime() => DateTime.Now;

    /// <summary>当前时间字符串 yyyy-MM-dd HH:mm:ss。</summary>
    public static string NowDateTimeStr() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    public static string DateTimeStr(DateTime t) => t.ToString("yyyy-MM-dd HH:mm:ss");

    /// <summary>计算两个日期相差天数（now - past）。</summary>
    public static int DaysBetween(DateTime now, DateTime past)
    {
        var hours = (now - past).TotalHours;
        return hours < 0 ? 0 : (int)(hours / 24);
    }
}
