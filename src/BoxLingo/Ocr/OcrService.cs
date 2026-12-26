using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace BoxLingo.Ocr;

public static class OcrService
{
    private const double MaxUpscale = 3.0;
    private const double MaxScaledPixels = 4_000_000; // 放大后的像素上限，避免占用过多内存

    /// <summary>系统当前可用的 OCR 语言标签（如 "en-US"）。</summary>
    public static IReadOnlyList<string> GetAvailableLanguages()
    {
        try
        {
            return OcrEngine.AvailableRecognizerLanguages.Select(l => l.LanguageTag).ToList();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    public static async Task<string> RecognizeAsync(Bitmap bitmap, string languageTag)
    {
        var engine = CreateEngine(languageTag)
            ?? throw new InvalidOperationException(
                $"未找到可用的 OCR 语言包（{languageTag}）。请在“设置 → 时间和语言”中安装相应语言。");

        // Windows.Media.Ocr 对小字识别不佳：先放大再识别
        using var prepared = PrepareForOcr(bitmap);
        var target = prepared ?? bitmap;

        using var softwareBitmap = ToSoftwareBitmap(target);
        var result = await engine.RecognizeAsync(softwareBitmap);
        var text = result.Text;

        if (string.IsNullOrWhiteSpace(text) && prepared is not null)
        {
            // 放大后没认出：退回原图再试一次
            using var original = ToSoftwareBitmap(bitmap);
            var fallback = await engine.RecognizeAsync(original);
            text = fallback.Text;
        }

        return text;
    }

    /// <summary>
    /// 把小图放大（最多 3 倍）以提升 Windows.Media.Ocr 对小字的识别率；
    /// 受引擎最大边长和像素预算限制，无需放大时返回 null。
    /// </summary>
    private static Bitmap? PrepareForOcr(Bitmap source)
    {
        var width = (double)source.Width;
        var height = (double)source.Height;
        if (width <= 0 || height <= 0)
            return null;

        var maxDim = (double)OcrEngine.MaxImageDimension;
        var scale = Math.Min(MaxUpscale, Math.Sqrt(MaxScaledPixels / (width * height)));
        scale = Math.Min(scale, maxDim / Math.Max(width, height));

        if (scale <= 1.02)
            return null;

        var scaledWidth = Math.Max(1, (int)Math.Round(width * scale));
        var scaledHeight = Math.Max(1, (int)Math.Round(height * scale));
        if (scaledWidth > maxDim || scaledHeight > maxDim)
            return null;

        var scaled = new Bitmap(scaledWidth, scaledHeight, PixelFormat.Format32bppArgb);
        try
        {
            using var g = Graphics.FromImage(scaled);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.DrawImage(source, new Rectangle(0, 0, scaledWidth, scaledHeight));
            return scaled;
        }
        catch
        {
            scaled.Dispose();
            return null;
        }
    }

    private static OcrEngine? CreateEngine(string languageTag)
    {
        try
        {
            // 1. 精确语言
            var engine = OcrEngine.TryCreateFromLanguage(new Language(languageTag));
            if (engine is not null)
                return engine;

            // 2. 前缀匹配（如 "en" → "en-US"）
            var match = OcrEngine.AvailableRecognizerLanguages
                .FirstOrDefault(l => l.LanguageTag.StartsWith(languageTag, StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                engine = OcrEngine.TryCreateFromLanguage(match);
                if (engine is not null)
                    return engine;
            }

            // 3. 用户配置文件语言
            engine = OcrEngine.TryCreateFromUserProfileLanguages();
            if (engine is not null)
                return engine;
        }
        catch
        {
            // OCR 组件异常时交由调用方降级处理
        }

        return null;
    }

    private static SoftwareBitmap ToSoftwareBitmap(Bitmap bitmap)
    {
        var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var length = data.Stride * data.Height;
            var bytes = new byte[length];
            Marshal.Copy(data.Scan0, bytes, 0, length);

            var buffer = WindowsRuntimeBuffer.Create(length);
            using (var stream = buffer.AsStream())
                stream.Write(bytes, 0, length);

            return SoftwareBitmap.CreateCopyFromBuffer(buffer, BitmapPixelFormat.Bgra8, bitmap.Width, bitmap.Height);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}
