using System.Net.Http;
using System.Text.Json;

namespace BoxLingo.Translation;

public sealed class BaiduTranslator : ITranslator
{
    private const string Endpoint = "https://fanyi-api.baidu.com/api/trans/vip/translate";

    private readonly string _appId;
    private readonly string _secretKey;
    private readonly HttpClient _http;
    private readonly bool _ownsHttpClient;

    public BaiduTranslator(string appId, string secretKey, HttpClient? http = null)
    {
        _appId = appId;
        _secretKey = secretKey;
        _ownsHttpClient = http is null;
        _http = http ?? new HttpClient();
    }

    public async Task<string> TranslateAsync(string text, string from, string to, CancellationToken ct = default)
    {
        var salt = Random.Shared.Next(100000, 999999).ToString();
        var sign = BaiduSign.Compute(_appId, text, salt, _secretKey);

        var query = $"q={Uri.EscapeDataString(text)}" +
                    $"&from={from}&to={to}" +
                    $"&appid={_appId}&salt={salt}&sign={sign}";

        var response = await _http.GetStringAsync($"{Endpoint}?{query}", ct);
        return ParseResponse(response);
    }

    public static string ParseResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.TryGetProperty("error_code", out var code))
        {
            var message = root.TryGetProperty("error_msg", out var msg) ? msg.GetString() : "";
            throw new InvalidOperationException($"翻译接口返回错误 {code.GetString()}: {message}");
        }

        var parts = root.GetProperty("trans_result").EnumerateArray()
            .Select(item => item.GetProperty("dst").GetString() ?? "")
            .ToList();

        return string.Join("\n", parts);
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
            _http.Dispose();
    }
}
