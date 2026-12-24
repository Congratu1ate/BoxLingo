using System.Net.Http;
using System.Text.Json;

namespace BoxLingo.Translation;

public sealed class YoudaoTranslator : ITranslator
{
    private const string Endpoint = "https://openapi.youdao.com/api";

    private readonly string _appKey;
    private readonly string _appSecret;
    private readonly HttpClient _http;
    private readonly bool _ownsHttpClient;

    public YoudaoTranslator(string appKey, string appSecret, HttpClient? http = null)
    {
        _appKey = appKey;
        _appSecret = appSecret;
        _ownsHttpClient = http is null;
        _http = http ?? new HttpClient();
    }

    public async Task<string> TranslateAsync(string text, string from, string to, CancellationToken ct = default)
    {
        var salt = Random.Shared.Next(0, 65536).ToString();
        var curtime = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var sign = YoudaoSign.Compute(_appKey, text, salt, curtime, _appSecret);

        var query = $"q={Uri.EscapeDataString(text)}" +
                    $"&from={ToYoudaoCode(from)}&to={ToYoudaoCode(to)}" +
                    $"&appKey={_appKey}&salt={salt}&sign={sign}&signType=v3&curtime={curtime}";

        var response = await _http.GetStringAsync($"{Endpoint}?{query}", ct);
        return ParseResponse(response);
    }

    public static string ParseResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var errorCode = root.TryGetProperty("errorCode", out var code) ? code.GetString() : null;
        if (!string.IsNullOrEmpty(errorCode) && errorCode != "0")
            throw new InvalidOperationException($"翻译接口返回错误 {errorCode}");

        var parts = root.GetProperty("translation").EnumerateArray()
            .Select(item => item.GetString() ?? "")
            .ToList();

        return string.Join("\n", parts);
    }

    /// <summary>把内部语言码映射为有道语言码（如 "zh" → "zh-CHS"）。</summary>
    public static string ToYoudaoCode(string code) => code switch
    {
        "zh" or "zh-CN" => "zh-CHS",
        "zh-TW" or "cht" => "zh-CHT",
        _ => code,
    };

    public void Dispose()
    {
        if (_ownsHttpClient)
            _http.Dispose();
    }
}
