using System.Text.RegularExpressions;

namespace BoxLingo.Text;

/// <summary>
/// 翻译前保护代码相关术语（路径、错误码、变量名），翻译后还原，
/// 避免变量名、路径、错误码被误译。
/// </summary>
public sealed class TermProtector
{
    // 占位符使用私用区字符（U+E000/U+E001），翻译引擎几乎不会改动
    private const char Open = '\uE000';
    private const char Close = '\uE001';

    private static readonly Regex Pattern = new(
        @"[A-Za-z]:\\[^\s""'<>|]+" +
        @"|/(?:[A-Za-z0-9_.-]+/)+[A-Za-z0-9_.-]+" +
        @"|\b(?:0x[0-9A-Fa-f]{2,}|[A-Z]{1,6}\d{3,})\b" +
        @"|\b[a-z][a-z0-9]*(?:_[a-z0-9]+)+\b" +
        @"|\b[A-Za-z][A-Za-z0-9]*(?:[a-z][A-Z]|[A-Z][a-z])[A-Za-z0-9]*\b",
        RegexOptions.Compiled);

    private static readonly Regex PlaceholderPattern = new($"\uE000(\\d+)\uE001", RegexOptions.Compiled);

    public string Protect(string text, out IReadOnlyList<string> terms)
    {
        var list = new List<string>();
        var protectedText = Pattern.Replace(text, m =>
        {
            list.Add(m.Value);
            return $"{Open}{list.Count - 1}{Close}";
        });
        terms = list;
        return protectedText;
    }

    public static string Restore(string text, IReadOnlyList<string> terms)
    {
        return PlaceholderPattern.Replace(text, m =>
        {
            if (int.TryParse(m.Groups[1].Value, out var i) && i >= 0 && i < terms.Count)
                return terms[i];
            return m.Value;
        });
    }
}
