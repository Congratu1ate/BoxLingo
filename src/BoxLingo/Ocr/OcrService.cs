using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace BoxLingo.Ocr;

public static class OcrService
{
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

        using var softwareBitmap = ToSoftwareBitmap(bitmap);
        var result = await engine.RecognizeAsync(softwareBitmap);
        return result.Text;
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
