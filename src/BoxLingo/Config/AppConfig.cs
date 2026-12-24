namespace BoxLingo.Config;

public sealed class AppConfig
{
    public string Hotkey { get; set; } = "Ctrl+Alt+T";

    public bool AutoStart { get; set; }

    public string SourceLanguage { get; set; } = "en";

    public string TargetLanguage { get; set; } = "zh";

    public string TranslationProvider { get; set; } = "youdao";

    /// <summary>应用 ID/Key（有道 appKey / 百度 appid）。</summary>
    public string TranslationAppId { get; set; } = "";

    /// <summary>应用密钥（有道 appSecret / 百度密钥）。DPAPI 加密存储。</summary>
    public string TranslationApiKey { get; set; } = "";
}
