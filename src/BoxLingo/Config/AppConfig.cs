namespace BoxLingo.Config;

public sealed class AppConfig
{
    public string Hotkey { get; set; } = "Ctrl+Alt+T";

    public bool AutoStart { get; set; }

    public string SourceLanguage { get; set; } = "en";

    public string TargetLanguage { get; set; } = "zh";

    public string TranslationProvider { get; set; } = "baidu";

    public string TranslationAppId { get; set; } = "";

    /// <summary>翻译接口密钥。后续版本使用 DPAPI 加密存储。</summary>
    public string TranslationApiKey { get; set; } = "";
}
