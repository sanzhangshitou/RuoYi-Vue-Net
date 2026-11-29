// 验证码（对应 Go 版 Infrastructure/captcha，使用 SkiaSharp 绘制）。
namespace RuoYi.Infrastructure;

using SkiaSharp;

public static class CaptchaService
{
    public const int Width = 160;
    public const int Height = 60;

    private const string CharSet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ23456789";

    private static readonly string[] CNumbers =
        { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" };

    /// <summary>数学计算验证码（对应 KaptchaTextCreator.getText）：返回展示表达式与答案。</summary>
    public static (string expr, string code) MathCaptcha()
    {
        int x = Random.Shared.Next(10), y = Random.Shared.Next(10);
        int result;
        string expr;
        switch (Random.Shared.Next(3))
        {
            case 0:
                result = x * y;
                expr = CNumbers[x] + "*" + CNumbers[y];
                break;
            case 1:
                if (x != 0 && y % x == 0)
                {
                    result = y / x;
                    expr = CNumbers[y] + "/" + CNumbers[x];
                }
                else
                {
                    result = x + y;
                    expr = CNumbers[x] + "+" + CNumbers[y];
                }
                break;
            default:
                if (x >= y)
                {
                    result = x - y;
                    expr = CNumbers[x] + "-" + CNumbers[y];
                }
                else
                {
                    result = y - x;
                    expr = CNumbers[y] + "-" + CNumbers[x];
                }
                break;
        }
        return (expr + "=?", result.ToString());
    }

    /// <summary>字符验证码：返回答案与裸 base64（JPEG）。</summary>
    public static (string code, string img) CharCaptcha()
    {
        var chars = new char[4];
        for (var i = 0; i < chars.Length; i++)
        {
            chars[i] = CharSet[Random.Shared.Next(CharSet.Length)];
        }
        var code = new string(chars);
        return (code, Render(code, 35, noise: true, blue: false));
    }

    /// <summary>渲染文本为裸 base64 JPEG（不含 data URI 前缀）。</summary>
    public static string Render(string text, int fontSize = 38, bool noise = false, bool blue = true)
    {
        using var bitmap = new SKBitmap(Width, Height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);

        using var border = new SKPaint
        {
            Color = blue ? new SKColor(105, 179, 90) : SKColors.Black,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1,
            IsAntialias = true
        };
        canvas.DrawRect(0, 0, Width - 1, Height - 1, border);

        using var typeface = SKTypeface.FromFamilyName("Arial") ?? SKTypeface.Default;
        using var paint = new SKPaint
        {
            Color = blue ? SKColors.Blue : SKColors.Black,
            IsAntialias = true,
            TextSize = fontSize,
            Typeface = typeface,
            TextAlign = SKTextAlign.Center
        };

        if (noise)
        {
            for (var i = 0; i < 30; i++)
            {
                using var dot = new SKPaint { Color = new SKColor(160, 160, 160), IsAntialias = true };
                canvas.DrawCircle(Random.Shared.Next(Width), Random.Shared.Next(Height), 1, dot);
            }
        }

        var metrics = paint.FontMetrics;
        var y = Height / 2f - (metrics.Ascent + metrics.Descent) / 2f;
        canvas.DrawText(text, Width / 2f, y, paint);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return Convert.ToBase64String(data.ToArray());
    }
}
