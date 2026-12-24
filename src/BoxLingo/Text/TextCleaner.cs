using System.Text.RegularExpressions;

namespace BoxLingo.Text;

public static class TextCleaner
{
    /// <summary>
    /// 规范化 OCR 输出：统一换行、合并空白、去除空行与行首尾空白。
    /// </summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        normalized = Regex.Replace(normalized, @"[ \t]+", " ");

        var lines = normalized.Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0);

        return string.Join("\n", lines);
    }
}
