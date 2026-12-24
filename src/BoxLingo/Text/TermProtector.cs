using System.Text.RegularExpressions;

namespace BoxLingo.Text;

/// <summary>
/// 翻译前保护代码相关术语（路径、错误码、变量名），翻译后还原，
/// 避免变量名、路径、错误码被误译。
/// </summary>
public sealed class TermProtector
{
    // 实测有道会破坏私用区字符占位符，改用 ASCII 占位符 [[BL0]]，可原样穿过翻译
    private const string Prefix = "[[BL";
    private const string Suffix = "]]";

    private static readonly Regex Pattern = new(
        @"[A-Za-z]:\\[^\s""'<>|]+" +
        @"|/(?:[A-Za-z0-9_.-]+/)+[A-Za-z0-9_.-]+" +
        @"|\b(?:0x[0-9A-Fa-f]{2,}|[A-Z]{1,6}\d{3,})\b" +
        @"|\b[a-z][a-z0-9]*(?:_[a-z0-9]+)+\b" +
        @"|\b[A-Za-z][A-Za-z0-9]*(?:[a-z][A-Z]|[A-Z][a-z])[A-Za-z0-9]*\b",
        RegexOptions.Compiled);

    private static readonly Regex PlaceholderPattern = new(@"\[\[BL(\d+)\]\]", RegexOptions.Compiled);

    public string Protect(string text, out IReadOnlyList<string> terms)
    {
        var list = new List<string>();
        var protectedText = Pattern.Replace(text, m =>
        {
            list.Add(m.Value);
            return $"{Prefix}{list.Count - 1}{Suffix}";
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
